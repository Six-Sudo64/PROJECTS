using LegacySummit.API.Data;
using LegacySummit.API.Models;
using LegacySummit.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace LegacySummit.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class TicketRequestsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ITicketingService _ticketing;
        private readonly ITicketTokenService _ticketTokens;
        private readonly IAuditService _audit;

        public TicketRequestsController(AppDbContext context, ITicketingService ticketing,
            ITicketTokenService ticketTokens, IAuditService audit)
        {
            _context = context;
            _ticketing = ticketing;
            _ticketTokens = ticketTokens;
            _audit = audit;
        }

        [HttpPost]
        [Authorize(Roles = SystemRoles.Client)]
        public async Task<IActionResult> Create(CreateTicketRequestDto dto)
        {
            var now = DateTime.UtcNow;
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == User.GetUserId());
            if (user == null) return BadRequest(new { message = "User account not found." });

            var eventItem = await _context.Events
                .Include(e => e.TicketTypes)
                .Include(e => e.PaymentMethods)
                .FirstOrDefaultAsync(e => e.EventId == dto.EventId);
            if (eventItem == null || eventItem.Status != EventStatuses.Published)
                return BadRequest(new { message = "This event is not currently accepting ticket requests." });
            if (eventItem.SalesOpenAt.HasValue && eventItem.SalesOpenAt > now)
                return BadRequest(new { message = "Ticket sales have not opened yet." });
            if (eventItem.SalesCloseAt.HasValue && eventItem.SalesCloseAt < now)
                return BadRequest(new { message = "Ticket sales have closed." });

            await ExpireReservations(eventItem.EventId, now);

            // Check if user already has an active request for this event
            var existingRequest = await _context.TicketRequests
                .Include(r => r.Attendee)
                .Where(r => r.EventId == eventItem.EventId &&
                    r.Attendee.UserId == user.UserId &&
                    r.Status != TicketRequestStatuses.Cancelled && r.Status != TicketRequestStatuses.Expired &&
                    r.Status != TicketRequestStatuses.Rejected && r.Status != TicketRequestStatuses.Refunded)
                .FirstOrDefaultAsync();

            if (existingRequest != null)
            {
                return Conflict(new { message = "You already have an active ticket request for this event." });
            }

            var ticketType = eventItem.TicketTypes.FirstOrDefault(t =>
                t.EventTicketTypeId == dto.EventTicketTypeId && t.IsActive);
            if (ticketType == null) return BadRequest(new { message = "The selected ticket type is unavailable." });

            var activeStatuses = ActiveReservationStatuses();
            var eventReserved = await _context.TicketRequests.CountAsync(r =>
                r.EventId == eventItem.EventId && activeStatuses.Contains(r.Status));
            var typeReserved = await _context.TicketRequests.CountAsync(r =>
                r.EventTicketTypeId == ticketType.EventTicketTypeId && activeStatuses.Contains(r.Status));
            if (eventReserved >= eventItem.Capacity || (ticketType.Capacity > 0 && typeReserved >= ticketType.Capacity))
                return Conflict(new { message = "This ticket type is currently full." });

            DiscountCode? discount = null;
            decimal discountAmount = 0;
            if (!string.IsNullOrWhiteSpace(dto.DiscountCode))
            {
                var code = dto.DiscountCode.Trim().ToUpperInvariant();
                discount = await _context.DiscountCodes.FirstOrDefaultAsync(d =>
                    d.EventId == eventItem.EventId && d.Code == code && d.IsActive);
                var reservedUses = discount == null ? 0 : await _context.TicketRequests.CountAsync(r =>
                    r.DiscountCodeId == discount.DiscountCodeId && activeStatuses.Contains(r.Status));
                if (discount == null || (discount.StartsAt.HasValue && discount.StartsAt > now) ||
                    (discount.ExpiresAt.HasValue && discount.ExpiresAt < now) ||
                    (discount.UsageLimit.HasValue && reservedUses >= discount.UsageLimit))
                {
                    return BadRequest(new { message = "The discount code is invalid or no longer available." });
                }

                discountAmount = discount.DiscountType == "percentage"
                    ? Math.Round(ticketType.Price * Math.Clamp(discount.Value, 0, 100) / 100m, 2)
                    : Math.Min(ticketType.Price, Math.Max(0, discount.Value));
            }

            // Create or update pending Attendee record for the ticket request
            var attendee = await _context.Attendees
                .FirstOrDefaultAsync(a => a.UserId == user.UserId);

            if (attendee == null)
            {
                // Create pending attendee record
                attendee = new Attendee
                {
                    UserId = user.UserId,
                    FirstName = user.FullName.Split(' ').FirstOrDefault() ?? string.Empty,
                    LastName = string.Join(" ", user.FullName.Split(' ').Skip(1)),
                    Email = user.Email,
                    Phone = user.Phone,
                    AttendeeTypeId = ticketType.EventTicketTypeId, // Will be updated based on final ticket type
                    RegistrationNumber = $"ATT-{DateTime.UtcNow:yyyy}-{CreateCode(12)}",
                    Status = "pending",
                    RegistrationDate = DateTime.UtcNow
                };
                _context.Attendees.Add(attendee);
                await _context.SaveChangesAsync();
            }

            var request = new TicketRequest
            {
                RequestNumber = $"REQ-{CreateCode(12)}",
                PaymentReference = $"PAY-{CreateCode(12)}",
                EventId = eventItem.EventId,
                UserId = user.UserId,
                AttendeeId = attendee.AttendeeId,
                EventTicketTypeId = ticketType.EventTicketTypeId,
                DiscountCodeId = discount?.DiscountCodeId,
                AllocationType = AllocationTypes.Paid,
                Status = ticketType.Price - discountAmount <= 0
                    ? TicketRequestStatuses.PendingApproval
                    : TicketRequestStatuses.AwaitingPayment,
                ListPrice = ticketType.Price,
                DiscountAmount = discountAmount,
                AmountDue = ticketType.Price - discountAmount,
                Currency = eventItem.Currency,
                RequestedAt = now,
                ReservationExpiresAt = now.AddMinutes(eventItem.ReservationMinutes),
                UpdatedAt = now
            };
            _context.TicketRequests.Add(request);
            await _context.SaveChangesAsync();
            await _audit.WriteAsync(User, HttpContext, "ticket_request.create", "TicketRequest",
                request.TicketRequestId.ToString(), $"Requested {ticketType.Name} for {eventItem.EventName}.",
                new { request.RequestNumber, request.AmountDue, request.Currency, request.DiscountAmount });

            return Ok(new
            {
                request.TicketRequestId, request.RequestNumber, request.PaymentReference,
                request.AmountDue, request.Currency, request.ReservationExpiresAt,
                paymentMethods = eventItem.PaymentMethods.Where(m => m.IsActive).OrderBy(m => m.SortOrder).Select(m => new
                {
                    m.EventPaymentMethodId, m.MethodType, m.DisplayName, m.Instructions,
                    m.AccountName, m.AccountIdentifier, m.BankName, m.BranchCode, m.MerchantCode,
                    m.IsAutomated, m.IsConfigured
                })
            });
        }

        [HttpGet("mine")]
        [Authorize(Roles = SystemRoles.Client)]
        public async Task<IActionResult> Mine()
        {
            var attendeeId = await _context.Attendees.Where(a => a.UserId == User.GetUserId())
                .Select(a => (int?)a.AttendeeId).FirstOrDefaultAsync();
            if (!attendeeId.HasValue) return Ok(Array.Empty<object>());

            var requests = await _context.TicketRequests
                .AsNoTracking()
                .Include(r => r.Event).ThenInclude(e => e.PaymentMethods)
                .Include(r => r.EventTicketType)
                .Include(r => r.Payments)
                .Include(r => r.Ticket)
                .Where(r => r.AttendeeId == attendeeId.Value)
                .OrderByDescending(r => r.RequestedAt)
                .ToListAsync();

            return Ok(requests.Select(r => new
            {
                r.TicketRequestId, r.RequestNumber, r.PaymentReference, r.Status, r.RejectionReason, r.AllocationType,
                r.ListPrice, r.DiscountAmount, r.CreditAmount, r.TaxAmount, r.CustomerFeeAmount,
                r.AmountDue, r.Currency, r.RequestedAt, r.ReservationExpiresAt,
                eventInfo = new
                {
                    r.Event.EventId, r.Event.EventName, r.Event.Venue, r.Event.VenueAddress,
                    r.Event.VenueLatitude, r.Event.VenueLongitude, r.Event.StartDate, r.Event.EndDate,
                    r.Event.MobileCheckInEnabled, r.Event.MobileCheckInOpenAt, r.Event.MobileCheckInCloseAt,
                    paymentMethods = r.Event.PaymentMethods.Where(m => m.IsActive).OrderBy(m => m.SortOrder).Select(m => new
                    {
                        m.EventPaymentMethodId, m.MethodType, m.DisplayName, m.Instructions,
                        m.AccountName, m.AccountIdentifier, m.BankName, m.BranchCode, m.MerchantCode,
                        m.IsAutomated, m.IsConfigured
                    })
                },
                ticketType = new { r.EventTicketType.EventTicketTypeId, r.EventTicketType.Name, r.EventTicketType.Benefits },
                payments = r.Payments.OrderByDescending(p => p.PaymentDate).Select(p => new
                {
                    p.PaymentId, p.Amount, p.RefundedAmount, p.ChargebackAmount,
                    p.Currency, p.PaymentMethod, p.Status,
                    p.ProviderTransactionId, p.PaymentDate, p.ApprovedAt, p.ReviewNotes
                }),
                ticket = r.Ticket == null ? null : new
                {
                    r.Ticket.TicketId, r.Ticket.TicketNumber, r.Ticket.Status, r.Ticket.IssuedAt,
                    r.Ticket.CheckedInAt, qrPayload = _ticketTokens.CreatePayload(r.Ticket)
                }
            }));
        }

        [HttpGet("queue")]
        [Authorize(Roles = SystemRoles.SystemAdmin + "," + SystemRoles.EventsTeam + "," +
            SystemRoles.Finance + "," + SystemRoles.InternalAuditor + "," +
            SystemRoles.GeneralManager + "," + SystemRoles.ManagingDirector)]
        public async Task<IActionResult> Queue()
        {
            var items = await _context.TicketRequests.AsNoTracking()
                .Include(r => r.Event)
                .Include(r => r.EventTicketType)
                .Include(r => r.Attendee)
                .Include(r => r.Payments)
                .Include(r => r.Approvals).ThenInclude(a => a.ActorUser)
                .Include(r => r.Ticket)
                .OrderByDescending(r => r.RequestedAt)
                .Select(r => new
                {
                    r.TicketRequestId, r.RequestNumber, r.PaymentReference, r.Status, r.RejectionReason, r.AllocationType,
                    r.ListPrice, r.DiscountAmount, r.CreditAmount, r.AmountDue, r.Currency,
                    r.AllocationReason, r.RequestedAt, r.ReservationExpiresAt,
                    eventInfo = new { r.Event.EventId, r.Event.EventName, r.Event.RequiredApprovals },
                    ticketType = r.EventTicketType.Name,
                    attendee = new { r.Attendee.AttendeeId, r.Attendee.FirstName, r.Attendee.LastName, r.Attendee.Email, r.Attendee.Phone },
                    payments = r.Payments.OrderByDescending(p => p.PaymentDate).Select(p => new
                    {
                        p.PaymentId, p.Amount, p.AmountDue, p.Currency, p.PaymentMethod, p.Status,
                        p.ProviderTransactionId, p.PaymentDate, proofCount = p.Proofs.Count
                    }),
                    approvals = r.Approvals.OrderBy(a => a.CreatedAt).Select(a => new
                    {
                        a.ApprovalRecordId, a.Decision, a.ApprovalLevel, a.Notes, a.CreatedAt,
                        actor = a.ActorUser.FullName
                    }),
                    ticket = r.Ticket == null ? null : new { r.Ticket.TicketNumber, r.Ticket.Status }
                })
                .ToListAsync();
            return Ok(items);
        }

        [HttpPost("allocate")]
        [Authorize(Roles = SystemRoles.SystemAdmin + "," + SystemRoles.EventsTeam + "," + SystemRoles.Finance)]
        public async Task<IActionResult> Allocate(AllocateTicketDto dto)
        {
            if (!new[] { AllocationTypes.Complimentary, AllocationTypes.Sponsor, AllocationTypes.Partner }.Contains(dto.AllocationType))
                return BadRequest(new { message = "Unknown allocation type." });
            if (string.IsNullOrWhiteSpace(dto.Reason))
                return BadRequest(new { message = "A reason is required for non-paid tickets." });

            var eventItem = await _context.Events.Include(e => e.TicketTypes)
                .FirstOrDefaultAsync(e => e.EventId == dto.EventId);
            var attendee = await _context.Attendees.FindAsync(dto.AttendeeId);
            var type = eventItem?.TicketTypes.FirstOrDefault(t => t.EventTicketTypeId == dto.EventTicketTypeId && t.IsActive);
            if (eventItem == null || attendee == null || type == null)
                return BadRequest(new { message = "Event, attendee or ticket type was not found." });

            if (dto.FundingContributionId.HasValue && !await _context.FundingContributions.AnyAsync(f =>
                    f.FundingContributionId == dto.FundingContributionId && f.EventId == eventItem.EventId))
                return BadRequest(new { message = "The sponsor or partner record does not belong to this event." });

            var now = DateTime.UtcNow;
            var request = new TicketRequest
            {
                RequestNumber = $"REQ-{CreateCode(12)}",
                PaymentReference = $"NCP-{CreateCode(12)}",
                EventId = eventItem.EventId,
                AttendeeId = attendee.AttendeeId,
                EventTicketTypeId = type.EventTicketTypeId,
                FundingContributionId = dto.FundingContributionId,
                AllocationType = dto.AllocationType,
                AllocationReason = dto.Reason.Trim(),
                Status = TicketRequestStatuses.PendingApproval,
                ListPrice = type.Price,
                DiscountAmount = type.Price,
                AmountDue = 0,
                Currency = eventItem.Currency,
                RequestedAt = now,
                ReservationExpiresAt = eventItem.EndDate,
                UpdatedAt = now
            };
            _context.TicketRequests.Add(request);
            await _context.SaveChangesAsync();
            await _audit.WriteAsync(User, HttpContext, "ticket.allocate_request", "TicketRequest",
                request.TicketRequestId.ToString(), $"Created a {dto.AllocationType} ticket allocation.",
                new { dto.Reason, faceValue = type.Price, attendee.AttendeeId });
            return Ok(new { request.TicketRequestId, request.RequestNumber, request.Status });
        }

        [HttpPost("{id:int}/approve-allocation")]
        [Authorize(Roles = SystemRoles.SystemAdmin + "," + SystemRoles.EventsTeam + "," +
            SystemRoles.Finance + "," + SystemRoles.GeneralManager + "," + SystemRoles.ManagingDirector)]
        public async Task<IActionResult> ApproveAllocation(int id, PaymentReviewDto dto)
        {
            var request = await _context.TicketRequests
                .Include(r => r.Event).ThenInclude(e => e.Approvers)
                .Include(r => r.Attendee)
                .Include(r => r.Approvals)
                .Include(r => r.Ticket)
                .FirstOrDefaultAsync(r => r.TicketRequestId == id);
            if (request == null) return NotFound(new { message = "Ticket request not found." });
            if (request.AllocationType == AllocationTypes.Paid && request.AmountDue > 0)
                return BadRequest(new { message = "Paid requests must be approved through the payment workflow." });
            if (request.Ticket != null || request.Status == TicketRequestStatuses.TicketIssued ||
                request.Status == TicketRequestStatuses.CheckedIn)
                return Conflict(new { message = "A ticket has already been issued for this request." });
            if (request.Status == TicketRequestStatuses.Rejected || request.Status == TicketRequestStatuses.Cancelled ||
                request.Status == TicketRequestStatuses.Expired || request.Status == TicketRequestStatuses.Refunded)
                return Conflict(new { message = $"A request in '{request.Status}' status cannot be approved." });

            var userId = User.GetUserId();
            if (!CanApprove(request.Event, userId, User.IsInRole(SystemRoles.SystemAdmin), User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value))
                return Forbid();
            if (request.Approvals.Any(a => a.ActorUserId == userId && a.Decision == "approved"))
                return Conflict(new { message = "You have already approved this request." });

            request.Approvals.Add(new ApprovalRecord
            {
                ActorUserId = userId,
                Decision = "approved",
                ApprovalLevel = NextApprovalLevel(request),
                Notes = dto.Notes.Trim(),
                CreatedAt = DateTime.UtcNow
            });
            var approvalCount = request.Approvals.Count(a => a.Decision == "approved");
            request.Status = approvalCount >= request.Event.RequiredApprovals
                ? TicketRequestStatuses.Approved
                : TicketRequestStatuses.PendingApproval;
            request.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            Ticket? ticket = null;
            if (approvalCount >= request.Event.RequiredApprovals)
                ticket = await _ticketing.IssueTicketAsync(request, userId);

            await _audit.WriteAsync(User, HttpContext, "ticket.allocation_approve", "TicketRequest", id.ToString(),
                $"Approved {request.AllocationType} ticket request {request.RequestNumber}.", new { dto.Notes, ticket?.TicketNumber });
            return Ok(new { request.Status, ticket?.TicketNumber, approvals = request.Approvals.Count(a => a.Decision == "approved"), required = request.Event.RequiredApprovals });
        }

        [HttpPost("{id:int}/reject-allocation")]
        [Authorize(Roles = SystemRoles.SystemAdmin + "," + SystemRoles.EventsTeam + "," +
            SystemRoles.Finance + "," + SystemRoles.GeneralManager + "," + SystemRoles.ManagingDirector)]
        public async Task<IActionResult> RejectAllocation(int id, RejectPaymentDto dto)
        {
            var request = await _context.TicketRequests
                .Include(r => r.Event).ThenInclude(e => e.Approvers)
                .Include(r => r.Attendee)
                .Include(r => r.Approvals)
                .Include(r => r.Ticket)
                .FirstOrDefaultAsync(r => r.TicketRequestId == id);
            if (request == null) return NotFound(new { message = "Ticket request not found." });
            if (request.AllocationType == AllocationTypes.Paid && request.AmountDue > 0)
                return BadRequest(new { message = "Paid requests must be rejected through the payment workflow." });
            if (request.Ticket != null || request.Status == TicketRequestStatuses.TicketIssued ||
                request.Status == TicketRequestStatuses.CheckedIn)
                return Conflict(new { message = "An issued ticket cannot be rejected." });
            if (request.Status == TicketRequestStatuses.Rejected)
                return Conflict(new { message = "This request has already been rejected." });
            if (request.Status == TicketRequestStatuses.Cancelled ||
                request.Status == TicketRequestStatuses.Expired ||
                request.Status == TicketRequestStatuses.Refunded)
                return Conflict(new { message = $"A request in '{request.Status}' status cannot be rejected." });

            var userId = User.GetUserId();
            if (!CanApprove(request.Event, userId, User.IsInRole(SystemRoles.SystemAdmin),
                    User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value))
                return Forbid();

            request.Status = TicketRequestStatuses.Rejected;
            request.RejectionReason = dto.Reason.Trim();
            request.UpdatedAt = DateTime.UtcNow;
            request.Approvals.Add(new ApprovalRecord
            {
                ActorUserId = userId,
                Decision = "rejected",
                Notes = dto.Reason.Trim(),
                CreatedAt = DateTime.UtcNow
            });
            if (!string.IsNullOrWhiteSpace(request.Attendee.Email))
                _context.NotificationLogs.Add(NewDecisionNotification(request, "email", request.Attendee.Email));
            if (!string.IsNullOrWhiteSpace(request.Attendee.Phone))
                _context.NotificationLogs.Add(NewDecisionNotification(request, "whatsapp", request.Attendee.Phone));
            await _context.SaveChangesAsync();
            await _audit.WriteAsync(User, HttpContext, "ticket.allocation_reject", "TicketRequest", id.ToString(),
                $"Rejected {request.AllocationType} ticket request {request.RequestNumber}.", new { dto.Reason });
            return Ok(new { request.Status, request.RejectionReason });
        }

        private async Task ExpireReservations(int eventId, DateTime now)
        {
            var expired = await _context.TicketRequests.Where(r => r.EventId == eventId &&
                    r.Status == TicketRequestStatuses.AwaitingPayment && r.ReservationExpiresAt < now)
                .ToListAsync();
            foreach (var item in expired) item.Status = TicketRequestStatuses.Expired;
            if (expired.Count > 0) await _context.SaveChangesAsync();
        }

        private static string[] ActiveReservationStatuses() => new[]
        {
            TicketRequestStatuses.AwaitingPayment, TicketRequestStatuses.PaymentSubmitted,
            TicketRequestStatuses.Underpaid, TicketRequestStatuses.OverpaidReview,
            TicketRequestStatuses.PendingApproval, TicketRequestStatuses.Approved,
            TicketRequestStatuses.TicketIssued, TicketRequestStatuses.CheckedIn
        };

        private static bool CanApprove(Event eventItem, int userId, bool isAdmin, string? role) =>
            isAdmin || eventItem.Approvers.Any(a => a.IsActive &&
                (a.UserId == userId || (!string.IsNullOrWhiteSpace(role) && a.ApproverRole == role)));

        private static int NextApprovalLevel(TicketRequest request) =>
            Math.Min(request.Event.RequiredApprovals, request.Approvals.Count(a => a.Decision == "approved") + 1);

        private static NotificationLog NewDecisionNotification(TicketRequest request, string channel, string recipient) => new()
        {
            TicketRequestId = request.TicketRequestId,
            Channel = channel,
            Recipient = recipient,
            TemplateName = "ticket_request_rejected",
            Status = "pending_configuration",
            CreatedAt = DateTime.UtcNow
        };

        private static string CreateCode(int length)
        {
            const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            Span<byte> bytes = stackalloc byte[length];
            RandomNumberGenerator.Fill(bytes);
            return new string(bytes.ToArray().Select(b => alphabet[b % alphabet.Length]).ToArray());
        }
    }
}
