using LegacySummit.API.Data;
using LegacySummit.API.Models;
using LegacySummit.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LegacySummit.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class EventsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IAuditService _audit;

        public EventsController(AppDbContext context, IAuditService audit)
        {
            _context = context;
            _audit = audit;
        }

        [HttpGet("public")]
        [AllowAnonymous]
        public async Task<IActionResult> PublicEvents()
        {
            var now = DateTime.UtcNow;
            var events = await _context.Events
                .AsNoTracking()
                .Where(e => e.Status == EventStatuses.Published &&
                    (!e.SalesOpenAt.HasValue || e.SalesOpenAt <= now) &&
                    (!e.SalesCloseAt.HasValue || e.SalesCloseAt >= now))
                .OrderBy(e => e.StartDate)
                .Select(e => new
                {
                    e.EventId, e.EventName, e.Description, e.Venue, e.VenueAddress,
                    e.VenueLatitude, e.VenueLongitude, e.StartDate, e.EndDate,
                    e.SalesOpenAt, e.SalesCloseAt, e.Capacity, e.Currency,
                    e.MobileCheckInEnabled, e.MobileCheckInOpenAt, e.MobileCheckInCloseAt,
                    e.EvaluationEnabled, e.EvaluationOpenAt, e.EvaluationCloseAt,
                    e.ContactEmail, e.ContactPhone,
                    registered = _context.TicketRequests.Count(r => r.EventId == e.EventId &&
                        r.Status != TicketRequestStatuses.Cancelled && r.Status != TicketRequestStatuses.Expired &&
                        r.Status != TicketRequestStatuses.Rejected),
                    ticketTypes = e.TicketTypes.Where(t => t.IsActive).OrderBy(t => t.SortOrder).Select(t => new
                    {
                        t.EventTicketTypeId, t.Name, t.Description, t.Benefits, t.Price, t.Capacity,
                        reserved = _context.TicketRequests.Count(r => r.EventTicketTypeId == t.EventTicketTypeId &&
                            r.Status != TicketRequestStatuses.Cancelled && r.Status != TicketRequestStatuses.Expired &&
                            r.Status != TicketRequestStatuses.Rejected)
                    }),
                    paymentMethods = e.PaymentMethods.Where(m => m.IsActive).OrderBy(m => m.SortOrder).Select(m => new
                    {
                        m.EventPaymentMethodId, m.MethodType, m.DisplayName, m.Instructions,
                        m.AccountName, m.AccountIdentifier, m.BankName, m.BranchCode, m.MerchantCode,
                        m.IsAutomated, m.IsConfigured
                    })
                })
                .ToListAsync();

            return Ok(events);
        }

        [HttpGet]
        [Authorize(Roles = SystemRoles.SystemAdmin + "," + SystemRoles.EventsTeam + "," +
            SystemRoles.Finance + "," + SystemRoles.InternalAuditor + "," +
            SystemRoles.GeneralManager + "," + SystemRoles.ManagingDirector + "," + SystemRoles.CheckInStaff)]
        public async Task<IActionResult> GetAll()
        {
            var events = await _context.Events
                .AsNoTracking()
                .Include(e => e.TicketTypes)
                .Include(e => e.PaymentMethods)
                .Include(e => e.Approvers).ThenInclude(a => a.User)
                .OrderByDescending(e => e.StartDate)
                .Select(e => new
                {
                    e.EventId, e.EventName, e.Description, e.Venue, e.VenueAddress,
                    e.VenueLatitude, e.VenueLongitude, e.StartDate, e.EndDate,
                    e.SalesOpenAt, e.SalesCloseAt, e.Capacity, e.Status, e.Currency,
                    e.ApprovalMode, e.RequiredApprovals, e.ReservationMinutes,
                    e.MobileCheckInEnabled, e.MobileCheckInOpenAt, e.MobileCheckInCloseAt,
                    e.CheckInRadiusMeters, e.SelfieRequired, e.LocationRequired,
                    e.EvaluationEnabled, e.EvaluationOpenAt, e.EvaluationCloseAt, e.IsLegacyArchive,
                    e.ContactEmail, e.ContactPhone, e.CreatedByUserId, e.CreatedAt, e.UpdatedAt,
                    registrations = _context.EventAttendances.Count(a => a.EventId == e.EventId),
                    issuedTickets = _context.EventAttendances.Count(a => a.EventId == e.EventId && a.Status != EventAttendanceStatuses.Cancelled),
                    checkedIn = _context.EventAttendances.Count(a => a.EventId == e.EventId && a.Status == EventAttendanceStatuses.Attended),
                    checkinEvidence = _context.CheckinLogs.Count(c => c.EventId == e.EventId),
                    evaluations = _context.Evaluations.Count(v => v.EventId == e.EventId),
                    externalScans = _context.ExternalScans.Count(s => s.EventId == e.EventId),
                    ticketTypes = e.TicketTypes.OrderBy(t => t.SortOrder).Select(t => new
                    {
                        t.EventTicketTypeId, t.Name, t.Description, t.Benefits, t.Price, t.Capacity, t.IsActive, t.SortOrder
                    }),
                    paymentMethods = e.PaymentMethods.OrderBy(m => m.SortOrder).Select(m => new
                    {
                        m.EventPaymentMethodId, m.MethodType, m.DisplayName, m.Instructions,
                        m.AccountName, m.AccountIdentifier, m.BankName, m.BranchCode, m.MerchantCode,
                        m.IsAutomated, m.IsConfigured, m.IsActive, m.SortOrder
                    }),
                    approvers = e.Approvers.Where(a => a.IsActive).OrderBy(a => a.ApprovalLevel).Select(a => new
                    {
                        a.EventApproverId, a.UserId, a.ApproverRole, a.ApprovalLevel, a.IsPrimary,
                        userName = a.User != null ? a.User.FullName : null
                    })
                })
                .ToListAsync();
            return Ok(events);
        }

        [HttpGet("{id:int}/operations")]
        [Authorize(Roles = SystemRoles.SystemAdmin + "," + SystemRoles.EventsTeam + "," +
            SystemRoles.Finance + "," + SystemRoles.InternalAuditor + "," +
            SystemRoles.GeneralManager + "," + SystemRoles.ManagingDirector)]
        public async Task<IActionResult> GetOperations(int id)
        {
            var eventItem = await _context.Events.AsNoTracking()
                .Where(e => e.EventId == id)
                .Select(e => new
                {
                    e.EventId, e.EventName, e.Description, e.Venue, e.VenueAddress,
                    e.VenueLatitude, e.VenueLongitude, e.StartDate, e.EndDate, e.Status,
                    e.Capacity, e.Currency, e.IsLegacyArchive, e.EvaluationEnabled,
                    e.EvaluationOpenAt, e.EvaluationCloseAt, e.ContactEmail, e.ContactPhone
                })
                .FirstOrDefaultAsync();
            if (eventItem == null) return NotFound(new { message = "Event not found." });

            var canSeeContacts = User.IsInRole(SystemRoles.SystemAdmin) ||
                User.IsInRole(SystemRoles.EventsTeam) || User.IsInRole(SystemRoles.Finance) ||
                User.IsInRole(SystemRoles.InternalAuditor);

            var attendees = await _context.EventAttendances.AsNoTracking()
                .Where(a => a.EventId == id)
                .OrderByDescending(a => a.Status == EventAttendanceStatuses.Attended)
                .ThenBy(a => a.Attendee.LastName)
                .Select(a => new
                {
                    a.EventAttendanceId, a.AttendeeId,
                    name = ((a.Attendee.FirstName ?? "") + " " + (a.Attendee.LastName ?? "")).Trim(),
                    email = canSeeContacts ? a.Attendee.Email : null,
                    phone = canSeeContacts ? a.Attendee.Phone : null,
                    a.Attendee.Organization, a.Attendee.Position, a.Attendee.Country,
                    ticketType = a.TicketTypeNameSnapshot,
                    a.Status, a.Source, a.RegisteredAt, a.CheckedInAt,
                    evaluationSubmitted = _context.Evaluations.Any(v => v.EventId == id && v.AttendeeId == a.AttendeeId)
                })
                .ToListAsync();

            var evaluationRows = await _context.Evaluations.AsNoTracking()
                .Where(e => e.EventId == id)
                .OrderByDescending(e => e.SubmittedAt)
                .Select(e => new
                {
                    e.EvaluationId, e.AttendeeId, e.OverallExperience, e.EventOrganisation,
                    e.VenueFacilities, e.ProgrammeContent, e.NetworkingRating, e.RecommendScore,
                    e.AttendAgain, e.BestPart, e.ChangeSuggestion, e.AdditionalComments, e.SubmittedAt
                })
                .ToListAsync();

            var externals = await _context.ExternalScans.AsNoTracking()
                .Where(s => eventItem.IsLegacyArchive && s.EventId == id)
                .OrderByDescending(s => s.ScannedAt)
                .Select(s => new { s.Id, s.QrCodeValue, s.DeviceInfo, s.ScannedAt })
                .ToListAsync();

            var checkinEvidence = await _context.CheckinLogs.CountAsync(c => c.EventId == id);
            var attended = attendees.Count(a => a.Status == EventAttendanceStatuses.Attended);
            return Ok(new
            {
                eventInfo = eventItem,
                metrics = new
                {
                    registrations = attendees.Count,
                    attended,
                    checkinEvidence,
                    externalScans = externals.Count,
                    evaluations = evaluationRows.Count,
                    attendanceRate = attendees.Count == 0 ? 0 : Math.Round(attended * 100m / attendees.Count, 1)
                },
                attendees,
                legacyExternalPanel = eventItem.IsLegacyArchive,
                externalScans = externals,
                evaluation = new
                {
                    responseCount = evaluationRows.Count,
                    averageExperience = evaluationRows.Count == 0 ? 0 : Math.Round(evaluationRows.Average(e => e.OverallExperience), 1),
                    averageRecommendation = evaluationRows.Count == 0 ? 0 : Math.Round(evaluationRows.Average(e => e.RecommendScore), 1),
                    responses = evaluationRows
                }
            });
        }

        [HttpGet("{id:int}")]
        [Authorize]
        public async Task<IActionResult> Get(int id)
        {
            var item = await _context.Events.AsNoTracking()
                .Include(e => e.TicketTypes)
                .Include(e => e.PaymentMethods)
                .Include(e => e.Approvers).ThenInclude(a => a.User)
                .FirstOrDefaultAsync(e => e.EventId == id);
            return item == null ? NotFound(new { message = "Event not found." }) : Ok(item);
        }

        [HttpPost]
        [Authorize(Roles = SystemRoles.SystemAdmin + "," + SystemRoles.EventsTeam)]
        public async Task<IActionResult> Create(EventUpsertDto dto)
        {
            var error = ValidateEvent(dto);
            if (error != null) return BadRequest(new { message = error });

            var item = new Event { CreatedByUserId = User.GetUserId(), CreatedAt = DateTime.UtcNow };
            ApplyEvent(item, dto);
            AddChildren(item, dto);
            _context.Events.Add(item);
            await _context.SaveChangesAsync();
            await _audit.WriteAsync(User, HttpContext, "event.create", "Event", item.EventId.ToString(),
                $"Created event {item.EventName}.", new { item.Status, item.ApprovalMode });
            return CreatedAtAction(nameof(Get), new { id = item.EventId }, new { item.EventId });
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = SystemRoles.SystemAdmin + "," + SystemRoles.EventsTeam)]
        public async Task<IActionResult> Update(int id, EventUpsertDto dto)
        {
            var item = await _context.Events
                .Include(e => e.TicketTypes)
                .Include(e => e.PaymentMethods)
                .Include(e => e.Approvers)
                .FirstOrDefaultAsync(e => e.EventId == id);
            if (item == null) return NotFound(new { message = "Event not found." });
            var error = ValidateEvent(dto, item.IsLegacyArchive);
            if (error != null) return BadRequest(new { message = error });

            var previous = new { item.EventName, item.Status, item.ApprovalMode, item.Capacity };
            ApplyEvent(item, dto);
            await UpdateChildren(item, dto);
            await _context.SaveChangesAsync();
            await _audit.WriteAsync(User, HttpContext, "event.update", "Event", id.ToString(),
                $"Updated event {item.EventName}.", new { previous, current = new { item.Status, item.ApprovalMode, item.Capacity } });
            return Ok(new { item.EventId });
        }

        private static string? ValidateEvent(EventUpsertDto dto, bool allowArchivedWithoutApprovers = false)
        {
            var allowedStatuses = new[] { EventStatuses.Draft, EventStatuses.Published, EventStatuses.SalesClosed, EventStatuses.Completed, EventStatuses.Cancelled };
            var allowedModes = new[] { ApprovalModes.Manual, ApprovalModes.Automatic, ApprovalModes.Hybrid };
            var allowedPaymentMethods = new[]
            {
                PaymentMethodTypes.MPesa, PaymentMethodTypes.MPesaMerchant,
                PaymentMethodTypes.EcoCash, PaymentMethodTypes.EcoCashMerchant,
                PaymentMethodTypes.BankTransfer, PaymentMethodTypes.Card, PaymentMethodTypes.PayPal,
                PaymentMethodTypes.Cash, PaymentMethodTypes.Other
            };
            var allowedApproverRoles = new[]
            {
                SystemRoles.SystemAdmin, SystemRoles.EventsTeam, SystemRoles.Finance,
                SystemRoles.GeneralManager, SystemRoles.ManagingDirector
            };
            if (dto.EndDate <= dto.StartDate) return "Event end date must be after the start date.";
            if (dto.SalesOpenAt.HasValue && dto.SalesCloseAt.HasValue && dto.SalesCloseAt <= dto.SalesOpenAt)
                return "Sales closing time must be after sales opening time.";
            if (!allowedStatuses.Contains(dto.Status)) return "Unknown event status.";
            if (!allowedModes.Contains(dto.ApprovalMode)) return "Unknown approval mode.";
            if (dto.Status == EventStatuses.Published && !dto.TicketTypes.Any(t => t.IsActive))
                return "A published event must have at least one ticket type.";
            if (dto.Status == EventStatuses.Published && !dto.PaymentMethods.Any(m => m.IsActive))
                return "A published event must have at least one payment method.";
            if (dto.PaymentMethods.Any(m => !allowedPaymentMethods.Contains(m.MethodType)))
                return "One or more payment methods are not supported.";
            if (dto.Approvers.Any(a => !allowedApproverRoles.Contains(a.ApproverRole)))
                return "Only administration, events, finance and management roles can approve ticket requests.";
            if (!allowArchivedWithoutApprovers &&
                (dto.ApprovalMode == ApprovalModes.Manual || dto.ApprovalMode == ApprovalModes.Hybrid) && dto.Approvers.Count == 0)
                return "Manual and hybrid approval require at least one responsible approver.";
            if (dto.ApprovalMode == ApprovalModes.Automatic)
                return "Automatic-only approval cannot be enabled until a trusted payment provider is configured. Use hybrid or manual approval.";
            if (dto.MobileCheckInEnabled)
            {
                if (!dto.SelfieRequired || !dto.LocationRequired)
                    return "Mobile/walk-in check-in must require both a live selfie and precise location evidence.";
                if (!dto.MobileCheckInOpenAt.HasValue || !dto.MobileCheckInCloseAt.HasValue)
                    return "Mobile check-in requires an opening and closing time.";
                if (dto.MobileCheckInCloseAt <= dto.MobileCheckInOpenAt)
                    return "Mobile check-in closing time must be after opening time.";
                if (!dto.VenueLatitude.HasValue || !dto.VenueLongitude.HasValue)
                    return "Mobile check-in requires verified venue coordinates.";
            }
            if (dto.EvaluationEnabled && dto.EvaluationOpenAt.HasValue && dto.EvaluationCloseAt.HasValue &&
                dto.EvaluationCloseAt <= dto.EvaluationOpenAt)
                return "Evaluation closing time must be after its opening time.";
            return null;
        }

        private static void ApplyEvent(Event item, EventUpsertDto dto)
        {
            item.EventName = dto.EventName.Trim();
            item.Description = dto.Description.Trim();
            item.Venue = dto.Venue.Trim();
            item.VenueAddress = dto.VenueAddress.Trim();
            item.VenueLatitude = dto.VenueLatitude;
            item.VenueLongitude = dto.VenueLongitude;
            item.StartDate = dto.StartDate.ToUniversalTime();
            item.EndDate = dto.EndDate.ToUniversalTime();
            item.SalesOpenAt = dto.SalesOpenAt?.ToUniversalTime();
            item.SalesCloseAt = dto.SalesCloseAt?.ToUniversalTime();
            item.Capacity = dto.Capacity;
            item.Status = dto.Status;
            item.Currency = dto.Currency.Trim().ToUpperInvariant();
            item.ApprovalMode = dto.ApprovalMode;
            item.RequiredApprovals = dto.RequiredApprovals;
            item.ReservationMinutes = dto.ReservationMinutes;
            item.MobileCheckInEnabled = dto.MobileCheckInEnabled;
            item.MobileCheckInOpenAt = dto.MobileCheckInOpenAt?.ToUniversalTime();
            item.MobileCheckInCloseAt = dto.MobileCheckInCloseAt?.ToUniversalTime();
            item.CheckInRadiusMeters = dto.CheckInRadiusMeters;
            item.SelfieRequired = dto.SelfieRequired;
            item.LocationRequired = dto.LocationRequired;
            item.EvaluationEnabled = dto.EvaluationEnabled;
            item.EvaluationOpenAt = dto.EvaluationOpenAt?.ToUniversalTime();
            item.EvaluationCloseAt = dto.EvaluationCloseAt?.ToUniversalTime();
            item.ContactEmail = dto.ContactEmail.Trim();
            item.ContactPhone = dto.ContactPhone.Trim();
            item.UpdatedAt = DateTime.UtcNow;
        }

        private static void AddChildren(Event item, EventUpsertDto dto)
        {
            foreach (var type in dto.TicketTypes)
                item.TicketTypes.Add(NewTicketType(type));
            foreach (var method in dto.PaymentMethods)
                item.PaymentMethods.Add(NewPaymentMethod(method));
            foreach (var approver in dto.Approvers)
                item.Approvers.Add(NewApprover(approver));
        }

        private async Task UpdateChildren(Event item, EventUpsertDto dto)
        {
            foreach (var model in item.TicketTypes)
            {
                var source = dto.TicketTypes.FirstOrDefault(t => t.EventTicketTypeId == model.EventTicketTypeId);
                if (source == null)
                {
                    model.IsActive = false;
                    continue;
                }
                ApplyTicketType(model, source);
            }
            foreach (var source in dto.TicketTypes.Where(t => !t.EventTicketTypeId.HasValue ||
                         item.TicketTypes.All(x => x.EventTicketTypeId != t.EventTicketTypeId)))
                item.TicketTypes.Add(NewTicketType(source));

            foreach (var model in item.PaymentMethods)
            {
                var source = dto.PaymentMethods.FirstOrDefault(m => m.EventPaymentMethodId == model.EventPaymentMethodId);
                if (source == null)
                {
                    model.IsActive = false;
                    continue;
                }
                ApplyPaymentMethod(model, source);
            }
            foreach (var source in dto.PaymentMethods.Where(m => !m.EventPaymentMethodId.HasValue ||
                         item.PaymentMethods.All(x => x.EventPaymentMethodId != m.EventPaymentMethodId)))
                item.PaymentMethods.Add(NewPaymentMethod(source));

            _context.EventApprovers.RemoveRange(item.Approvers);
            item.Approvers.Clear();
            foreach (var source in dto.Approvers)
                item.Approvers.Add(NewApprover(source));
            await Task.CompletedTask;
        }

        private static EventTicketType NewTicketType(EventTicketTypeDto dto)
        {
            var item = new EventTicketType();
            ApplyTicketType(item, dto);
            return item;
        }

        private static void ApplyTicketType(EventTicketType item, EventTicketTypeDto dto)
        {
            item.Name = dto.Name.Trim();
            item.Description = dto.Description.Trim();
            item.Benefits = dto.Benefits.Trim();
            item.Price = dto.Price;
            item.Capacity = dto.Capacity;
            item.IsActive = dto.IsActive;
            item.SortOrder = dto.SortOrder;
        }

        private static EventPaymentMethod NewPaymentMethod(EventPaymentMethodDto dto)
        {
            var item = new EventPaymentMethod();
            ApplyPaymentMethod(item, dto);
            return item;
        }

        private static void ApplyPaymentMethod(EventPaymentMethod item, EventPaymentMethodDto dto)
        {
            item.MethodType = dto.MethodType.Trim();
            item.DisplayName = dto.DisplayName.Trim();
            item.Instructions = dto.Instructions.Trim();
            item.AccountName = dto.AccountName.Trim();
            item.AccountIdentifier = dto.AccountIdentifier.Trim();
            item.BankName = dto.BankName.Trim();
            item.BranchCode = dto.BranchCode.Trim();
            item.MerchantCode = dto.MerchantCode.Trim();
            item.IsAutomated = dto.IsAutomated;
            item.IsActive = dto.IsActive;
            item.SortOrder = dto.SortOrder;
            // Provider adapters will set this after credentials and callbacks are verified.
            if (!item.IsConfigured) item.IsConfigured = false;
        }

        private static EventApprover NewApprover(EventApproverDto dto) => new()
        {
            UserId = dto.UserId,
            ApproverRole = dto.ApproverRole.Trim(),
            ApprovalLevel = dto.ApprovalLevel,
            IsPrimary = dto.IsPrimary,
            IsActive = dto.IsActive
        };
    }
}
