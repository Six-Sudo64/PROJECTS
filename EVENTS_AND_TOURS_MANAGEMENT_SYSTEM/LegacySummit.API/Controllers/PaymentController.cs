using LegacySummit.API.Data;
using LegacySummit.API.Models;
using LegacySummit.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Security.Cryptography;

namespace LegacySummit.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class PaymentController : ControllerBase
    {
        private const long MaxProofBytes = 5 * 1024 * 1024;
        private static readonly string[] AllowedProofTypes = { "image/jpeg", "image/png", "application/pdf" };

        private readonly AppDbContext _context;
        private readonly ITicketingService _ticketing;
        private readonly IAuditService _audit;

        public PaymentController(AppDbContext context, ITicketingService ticketing, IAuditService audit)
        {
            _context = context;
            _ticketing = ticketing;
            _audit = audit;
        }

        [HttpPost("submit")]
        [Authorize(Roles = SystemRoles.Client)]
        [RequestSizeLimit(MaxProofBytes + 1024 * 512)]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> Submit([FromForm] PaymentSubmissionDto dto)
        {
            var proof = dto.Proof;
            if (proof == null || proof.Length == 0)
                return BadRequest(new { message = "Payment proof is required." });
            if (proof.Length > MaxProofBytes)
                return BadRequest(new { message = "Payment proof must not exceed 5 MB." });
            if (!AllowedProofTypes.Contains(proof.ContentType.ToLowerInvariant()))
                return BadRequest(new { message = "Payment proof must be a JPG, PNG or PDF file." });
            if (string.IsNullOrWhiteSpace(dto.TransactionReference))
                return BadRequest(new { message = "The payment transaction reference is required." });
            if (dto.Amount <= 0)
                return BadRequest(new { message = "The paid amount must be greater than zero." });

            var attendeeId = await _context.Attendees
                .Where(a => a.UserId == User.GetUserId())
                .Select(a => (int?)a.AttendeeId)
                .FirstOrDefaultAsync();
            if (!attendeeId.HasValue) return BadRequest(new { message = "Attendee profile not found." });

            var request = await _context.TicketRequests
                .Include(r => r.Event).ThenInclude(e => e.PaymentMethods)
                .Include(r => r.Payments)
                .FirstOrDefaultAsync(r => r.TicketRequestId == dto.TicketRequestId && r.AttendeeId == attendeeId.Value);
            if (request == null) return NotFound(new { message = "Ticket request not found." });
            if (request.Status != TicketRequestStatuses.AwaitingPayment &&
                request.Status != TicketRequestStatuses.Underpaid &&
                request.Status != TicketRequestStatuses.OverpaidReview)
                return Conflict(new { message = $"Payment cannot be submitted while the request is '{request.Status}'." });
            if (request.ReservationExpiresAt < DateTime.UtcNow)
            {
                request.Status = TicketRequestStatuses.Expired;
                await _context.SaveChangesAsync();
                return Conflict(new { message = "The ticket reservation has expired. Request the ticket again." });
            }

            var method = request.Event.PaymentMethods.FirstOrDefault(m =>
                m.EventPaymentMethodId == dto.EventPaymentMethodId && m.IsActive);
            if (method == null) return BadRequest(new { message = "The selected payment method is unavailable." });
            if ((method.MethodType == PaymentMethodTypes.Card || method.MethodType == PaymentMethodTypes.PayPal) && !method.IsConfigured)
                return BadRequest(new { message = $"{method.DisplayName} is not connected yet. Choose another enabled payment method." });
            if (method.IsAutomated && method.IsConfigured)
                return BadRequest(new { message = "Use the provider checkout for this automated payment method." });

            var providerReference = dto.TransactionReference.Trim();
            if (await _context.Payments.AnyAsync(p => p.ProviderTransactionId == providerReference))
                return Conflict(new { message = "This transaction reference has already been submitted." });

            await using var memory = new MemoryStream();
            await proof.CopyToAsync(memory);
            var proofBytes = memory.ToArray();
            if (!UploadSignatureValidator.Matches(proofBytes, proof.ContentType))
                return BadRequest(new { message = "Payment proof content does not match its file type." });
            var proofHash = Convert.ToHexString(SHA256.HashData(proofBytes));

            var previouslySubmitted = request.Payments
                .Where(CountsTowardSubmittedTotal)
                .Sum(p => Math.Max(0, p.Amount - p.RefundedAmount - p.ChargebackAmount));
            var submittedTotal = previouslySubmitted + dto.Amount;
            var amountStatus = submittedTotal < request.AmountDue
                ? PaymentStatuses.Underpaid
                : submittedTotal > request.AmountDue
                    ? PaymentStatuses.OverpaidReview
                    : PaymentStatuses.Submitted;
            var requestStatus = amountStatus switch
            {
                PaymentStatuses.Underpaid => TicketRequestStatuses.Underpaid,
                PaymentStatuses.OverpaidReview => TicketRequestStatuses.OverpaidReview,
                _ => TicketRequestStatuses.PendingApproval
            };

            var payment = new Payment
            {
                AttendeeId = attendeeId.Value,
                TicketRequestId = request.TicketRequestId,
                EventPaymentMethodId = method.EventPaymentMethodId,
                Amount = dto.Amount,
                AmountDue = request.AmountDue,
                NetSettledAmount = dto.Amount,
                Currency = request.Currency,
                PaymentMethod = method.MethodType,
                TransactionRef = $"SYS-{Guid.NewGuid():N}",
                ProviderTransactionId = providerReference,
                Status = amountStatus,
                PaymentDate = DateTime.UtcNow,
                PaidAt = dto.PaidAt?.ToUniversalTime(),
                PayerName = dto.PayerName.Trim(),
                PayerPhone = dto.PayerPhone.Trim(),
                UpdatedAt = DateTime.UtcNow,
                Proofs = new List<PaymentProof>
                {
                    new()
                    {
                        FileName = Path.GetFileName(proof.FileName),
                        ContentType = proof.ContentType.ToLowerInvariant(),
                        FileData = proofBytes,
                        Sha256 = proofHash,
                        UploadedAt = DateTime.UtcNow,
                        UploadedByUserId = User.GetUserId()
                    }
                }
            };
            request.Status = requestStatus;
            request.UpdatedAt = DateTime.UtcNow;
            _context.Payments.Add(payment);
            await _context.SaveChangesAsync();

            await _audit.WriteAsync(User, HttpContext, "payment.submit", "Payment", payment.PaymentId.ToString(),
                $"Submitted payment evidence for request {request.RequestNumber}.",
                new { payment.Amount, payment.AmountDue, payment.Currency, payment.PaymentMethod, payment.Status, proofHash });

            return Ok(new
            {
                payment.PaymentId, payment.Status, requestStatus,
                submittedTotal, request.AmountDue,
                message = amountStatus switch
                {
                    PaymentStatuses.Underpaid => "Payment recorded as underpaid and cannot be approved yet.",
                    PaymentStatuses.OverpaidReview => "Payment recorded and flagged for overpayment review.",
                    _ => "Payment evidence submitted to the assigned approver."
                }
            });
        }

        [HttpGet]
        [Authorize(Roles = SystemRoles.SystemAdmin + "," + SystemRoles.EventsTeam + "," +
            SystemRoles.Finance + "," + SystemRoles.InternalAuditor + "," +
            SystemRoles.GeneralManager + "," + SystemRoles.ManagingDirector)]
        public async Task<IActionResult> GetPayments([FromQuery] int? eventId = null)
        {
            var query = _context.Payments.AsNoTracking()
                .Where(p => !eventId.HasValue || (p.TicketRequest != null && p.TicketRequest.EventId == eventId));
            var payments = await query.OrderByDescending(p => p.PaymentDate).Select(p => new
            {
                p.PaymentId, p.Amount, p.AmountDue, p.ProcessingFee, p.RefundedAmount,
                p.ChargebackAmount, p.NetSettledAmount, p.Currency, p.PaymentMethod,
                p.ProviderTransactionId, p.Status, p.PaymentDate, p.PaidAt, p.VerifiedAt,
                p.VerifiedByUserId, p.ApprovedAt, p.ApprovedByUserId, p.IsAutomatedVerification,
                p.PayerName, p.PayerPhone, p.ReviewNotes,
                proofCount = p.Proofs.Count,
                proofs = p.Proofs.OrderByDescending(proof => proof.UploadedAt).Select(proof => new
                {
                    proof.PaymentProofId, proof.FileName, proof.ContentType,
                    proof.Sha256, proof.IsProviderGenerated, proof.UploadedAt
                }),
                request = p.TicketRequest == null ? null : new
                {
                    p.TicketRequest.TicketRequestId, p.TicketRequest.RequestNumber,
                    p.TicketRequest.PaymentReference, p.TicketRequest.Status,
                    eventId = p.TicketRequest.EventId,
                    eventName = p.TicketRequest.Event.EventName,
                    approvalCount = p.TicketRequest.Approvals.Count(a => a.Decision == "approved"),
                    requiredApprovals = p.TicketRequest.Event.RequiredApprovals,
                    ticketType = p.TicketRequest.EventTicketType.Name,
                    attendeeName = (p.Attendee.FirstName ?? "") + " " + (p.Attendee.LastName ?? ""),
                    p.Attendee.Email, p.Attendee.Phone
                }
            }).ToListAsync();
            return Ok(payments);
        }

        [HttpGet("{paymentId:int}/proof/{proofId:int}")]
        [Authorize]
        public async Task<IActionResult> GetProof(int paymentId, int proofId)
        {
            var proof = await _context.PaymentProofs
                .Include(p => p.Payment).ThenInclude(p => p.Attendee)
                .FirstOrDefaultAsync(p => p.PaymentProofId == proofId && p.PaymentId == paymentId);
            if (proof == null) return NotFound();

            var isOwner = proof.Payment.Attendee.UserId == User.GetUserId();
            var canReview = User.IsInRole(SystemRoles.SystemAdmin) || User.IsInRole(SystemRoles.EventsTeam) ||
                User.IsInRole(SystemRoles.Finance) || User.IsInRole(SystemRoles.InternalAuditor) ||
                User.IsInRole(SystemRoles.GeneralManager) || User.IsInRole(SystemRoles.ManagingDirector);
            if (!isOwner && !canReview) return Forbid();

            return File(proof.FileData, proof.ContentType, proof.FileName);
        }

        [HttpPost("{id:int}/approve")]
        [Authorize(Roles = SystemRoles.SystemAdmin + "," + SystemRoles.EventsTeam + "," +
            SystemRoles.Finance + "," + SystemRoles.GeneralManager + "," + SystemRoles.ManagingDirector)]
        public async Task<IActionResult> Approve(int id, PaymentReviewDto dto)
        {
            var payment = await _context.Payments
                .Include(p => p.Proofs)
                .Include(p => p.TicketRequest!).ThenInclude(r => r.Event).ThenInclude(e => e.Approvers)
                .Include(p => p.TicketRequest!).ThenInclude(r => r.Attendee)
                .Include(p => p.TicketRequest!).ThenInclude(r => r.Approvals)
                .Include(p => p.TicketRequest!).ThenInclude(r => r.Ticket)
                .Include(p => p.TicketRequest!).ThenInclude(r => r.Payments).ThenInclude(p => p.Proofs)
                .FirstOrDefaultAsync(p => p.PaymentId == id);
            if (payment?.TicketRequest == null) return NotFound(new { message = "Payment request not found." });
            if (payment.Status == PaymentStatuses.Approved)
                return Conflict(new { message = "This payment is already approved." });
            if (payment.Status == PaymentStatuses.Rejected || payment.Status == PaymentStatuses.Refunded ||
                payment.Status == PaymentStatuses.Chargeback || payment.Status == PaymentStatuses.Failed)
                return Conflict(new { message = $"A payment in '{payment.Status}' status cannot be approved." });
            if (!CountsTowardSubmittedTotal(payment))
                return Conflict(new { message = "This payment has not been submitted or provider-verified yet." });

            var request = payment.TicketRequest;
            if (request.Ticket != null)
                return Conflict(new { message = "A ticket has already been issued for this request." });
            var componentPayments = request.Payments.Where(CountsTowardSubmittedTotal).ToList();
            var submittedTotal = componentPayments.Sum(p =>
                Math.Max(0, p.Amount - p.RefundedAmount - p.ChargebackAmount));
            if (submittedTotal < request.AmountDue)
                return BadRequest(new
                {
                    message = "The combined submitted payments do not yet cover the ticket price.",
                    submittedTotal,
                    request.AmountDue
                });
            if (submittedTotal > request.AmountDue && string.IsNullOrWhiteSpace(dto.Notes))
                return BadRequest(new { message = "Overpayment approval requires review notes." });
            if (componentPayments.Any(p => p.Proofs.Count == 0 && !p.IsAutomatedVerification))
                return BadRequest(new { message = "Payment evidence is missing from one or more submitted transactions." });

            var userId = User.GetUserId();
            var role = User.FindFirstValue(ClaimTypes.Role);
            var canApprove = User.IsInRole(SystemRoles.SystemAdmin) || request.Event.Approvers.Any(a =>
                a.IsActive && (a.UserId == userId || a.ApproverRole == role));
            if (!canApprove) return Forbid();
            if (request.Approvals.Any(a => a.ActorUserId == userId && a.Decision == "approved"))
                return Conflict(new { message = "You have already approved this ticket request." });

            var approval = new ApprovalRecord
            {
                TicketRequestId = request.TicketRequestId,
                PaymentId = payment.PaymentId,
                ActorUserId = userId,
                Decision = "approved",
                ApprovalLevel = Math.Min(request.Event.RequiredApprovals,
                    request.Approvals.Count(a => a.Decision == "approved") + 1),
                Notes = dto.Notes.Trim(),
                CreatedAt = DateTime.UtcNow
            };
            _context.ApprovalRecords.Add(approval);
            var approvalCount = request.Approvals.Count(a => a.Decision == "approved") + 1;
            request.Status = approvalCount >= request.Event.RequiredApprovals
                ? TicketRequestStatuses.Approved
                : TicketRequestStatuses.PendingApproval;
            request.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            Ticket? ticket = null;
            if (approvalCount >= request.Event.RequiredApprovals)
            {
                var now = DateTime.UtcNow;
                foreach (var component in componentPayments)
                {
                    component.Status = PaymentStatuses.Approved;
                    component.ApprovedAt = now;
                    component.ApprovedByUserId = userId;
                    component.VerifiedAt ??= now;
                    component.VerifiedByUserId ??= userId;
                    component.ReviewNotes = dto.Notes.Trim();
                    component.NetSettledAmount = component.Amount - component.ProcessingFee -
                        component.RefundedAmount - component.ChargebackAmount;
                    component.UpdatedAt = now;
                }
                await _context.SaveChangesAsync();
                ticket = await _ticketing.IssueTicketAsync(request, userId);
            }

            await _audit.WriteAsync(User, HttpContext, "payment.approve", "Payment", payment.PaymentId.ToString(),
                $"Approved payment for request {request.RequestNumber}.",
                new { dto.Notes, submittedTotal, request.AmountDue, approvalCount, required = request.Event.RequiredApprovals, ticket?.TicketNumber });
            return Ok(new
            {
                paymentStatus = payment.Status, requestStatus = request.Status, approvalCount,
                requiredApprovals = request.Event.RequiredApprovals, ticket?.TicketNumber
            });
        }

        [HttpPost("{id:int}/reject")]
        [Authorize(Roles = SystemRoles.SystemAdmin + "," + SystemRoles.EventsTeam + "," +
            SystemRoles.Finance + "," + SystemRoles.GeneralManager + "," + SystemRoles.ManagingDirector)]
        public async Task<IActionResult> Reject(int id, RejectPaymentDto dto)
        {
            var payment = await _context.Payments
                .Include(p => p.TicketRequest!).ThenInclude(r => r.Event).ThenInclude(e => e.Approvers)
                .Include(p => p.TicketRequest!).ThenInclude(r => r.Attendee)
                .Include(p => p.TicketRequest!).ThenInclude(r => r.Ticket)
                .FirstOrDefaultAsync(p => p.PaymentId == id);
            if (payment?.TicketRequest == null) return NotFound(new { message = "Payment not found." });
            if (payment.TicketRequest.Ticket != null || payment.Status == PaymentStatuses.Approved ||
                payment.Status == PaymentStatuses.Refunded || payment.Status == PaymentStatuses.Chargeback)
                return Conflict(new { message = "A finalized payment or issued ticket cannot be rejected." });
            if (payment.Status == PaymentStatuses.Rejected)
                return Conflict(new { message = "This payment has already been rejected." });

            var userId = User.GetUserId();
            var role = User.FindFirstValue(ClaimTypes.Role);
            if (!User.IsInRole(SystemRoles.SystemAdmin) && !payment.TicketRequest.Event.Approvers.Any(a =>
                    a.IsActive && (a.UserId == userId || a.ApproverRole == role)))
                return Forbid();

            payment.Status = PaymentStatuses.Rejected;
            payment.ReviewNotes = dto.Reason.Trim();
            payment.UpdatedAt = DateTime.UtcNow;
            payment.TicketRequest.Status = TicketRequestStatuses.Rejected;
            payment.TicketRequest.RejectionReason = dto.Reason.Trim();
            payment.TicketRequest.UpdatedAt = DateTime.UtcNow;
            _context.ApprovalRecords.Add(new ApprovalRecord
            {
                TicketRequestId = payment.TicketRequest.TicketRequestId,
                PaymentId = payment.PaymentId,
                ActorUserId = userId,
                Decision = "rejected",
                Notes = dto.Reason.Trim(),
                CreatedAt = DateTime.UtcNow
            });
            var attendee = payment.TicketRequest.Attendee;
            if (!string.IsNullOrWhiteSpace(attendee.Email))
            {
                _context.NotificationLogs.Add(new NotificationLog
                {
                    TicketRequestId = payment.TicketRequest.TicketRequestId,
                    Channel = "email",
                    Recipient = attendee.Email,
                    TemplateName = "ticket_request_rejected",
                    Status = "pending_configuration",
                    CreatedAt = DateTime.UtcNow
                });
            }
            if (!string.IsNullOrWhiteSpace(attendee.Phone))
            {
                _context.NotificationLogs.Add(new NotificationLog
                {
                    TicketRequestId = payment.TicketRequest.TicketRequestId,
                    Channel = "whatsapp",
                    Recipient = attendee.Phone,
                    TemplateName = "ticket_request_rejected",
                    Status = "pending_configuration",
                    CreatedAt = DateTime.UtcNow
                });
            }
            await _context.SaveChangesAsync();
            await _audit.WriteAsync(User, HttpContext, "payment.reject", "Payment", id.ToString(),
                $"Rejected payment for request {payment.TicketRequest.RequestNumber}.", new { dto.Reason });
            return Ok(new { payment.Status, requestStatus = payment.TicketRequest.Status });
        }

        [HttpPost("{id:int}/adjustment")]
        [Authorize(Roles = SystemRoles.SystemAdmin + "," + SystemRoles.Finance)]
        public async Task<IActionResult> Adjustment(int id, PaymentAdjustmentDto dto)
        {
            var payment = await _context.Payments
                .Include(p => p.TicketRequest!).ThenInclude(r => r.Ticket)
                .Include(p => p.TicketRequest!).ThenInclude(r => r.Payments)
                .FirstOrDefaultAsync(p => p.PaymentId == id);
            if (payment == null) return NotFound(new { message = "Payment not found." });
            if (dto.Type != "refund" && dto.Type != "chargeback")
                return BadRequest(new { message = "Adjustment type must be refund or chargeback." });
            if (dto.Amount > payment.Amount - payment.RefundedAmount - payment.ChargebackAmount)
                return BadRequest(new { message = "Adjustment exceeds the remaining collected amount." });

            if (dto.Type == "refund")
            {
                payment.RefundedAmount += dto.Amount;
                payment.Status = payment.RefundedAmount >= payment.Amount ? PaymentStatuses.Refunded : payment.Status;
            }
            else
            {
                payment.ChargebackAmount += dto.Amount;
                payment.Status = PaymentStatuses.Chargeback;
            }
            payment.NetSettledAmount = payment.Amount - payment.ProcessingFee - payment.RefundedAmount - payment.ChargebackAmount;
            payment.ReviewNotes = string.Join(" | ", new[] { payment.ReviewNotes, $"{dto.Type}: {dto.Amount} - {dto.Reason}" }.Where(x => !string.IsNullOrWhiteSpace(x)));
            payment.UpdatedAt = DateTime.UtcNow;
            if (payment.TicketRequest != null)
            {
                var requestSettled = payment.TicketRequest.Payments.Sum(p => p.NetSettledAmount);
                if (requestSettled < payment.TicketRequest.AmountDue)
                {
                    payment.TicketRequest.Status = TicketRequestStatuses.Refunded;
                    if (payment.TicketRequest.Ticket != null)
                        payment.TicketRequest.Ticket.Status = TicketStatuses.Void;
                }
            }
            await _context.SaveChangesAsync();
            await _audit.WriteAsync(User, HttpContext, $"payment.{dto.Type}", "Payment", id.ToString(),
                $"Recorded {dto.Type} adjustment.", new { dto.Amount, dto.Reason, payment.NetSettledAmount });
            return Ok(new { payment.Status, payment.RefundedAmount, payment.ChargebackAmount, payment.NetSettledAmount });
        }

        [HttpPost("initiate")]
        [AllowAnonymous]
        public IActionResult LegacyInitiate() => BadRequest(new
        {
            message = "Create an event ticket request first, then use the payment method returned by that request."
        });

        [HttpPost("confirm")]
        [AllowAnonymous]
        public IActionResult LegacyConfirm() => BadRequest(new
        {
            message = "Direct payment confirmation is disabled. Payments require provider verification or assigned approval."
        });

        private static bool CountsTowardSubmittedTotal(Payment payment) => payment.Status is
            PaymentStatuses.Submitted or PaymentStatuses.Underpaid or PaymentStatuses.OverpaidReview or
            PaymentStatuses.ProviderVerified or PaymentStatuses.Approved;
    }
}
