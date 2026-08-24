using LegacySummit.API.Data;
using LegacySummit.API.Models;
using LegacySummit.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace LegacySummit.API.Controllers
{
    [ApiController]
    [Route("api/EventOperations")]
    [Authorize(Roles = SystemRoles.SystemAdmin + "," + SystemRoles.EventsTeam + "," +
        SystemRoles.Finance + "," + SystemRoles.InternalAuditor + "," +
        SystemRoles.GeneralManager + "," + SystemRoles.ManagingDirector + "," + SystemRoles.CheckInStaff)]
    public class EventOperationsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IAuditService _audit;

        public EventOperationsController(AppDbContext context, IAuditService audit)
        {
            _context = context;
            _audit = audit;
        }

        [HttpGet("events/{eventId:int}")]
        public async Task<IActionResult> GetEventOperations(int eventId)
        {
            var eventInfo = await _context.Events.AsNoTracking()
                .Where(e => e.EventId == eventId)
                .Select(e => new { e.EventId, e.EventName, e.StartDate, e.EndDate, e.Status, e.Venue })
                .FirstOrDefaultAsync();
            if (eventInfo == null) return NotFound(new { message = "Event not found." });

            var now = DateTime.UtcNow;
            var items = await _context.EventWorkItems.AsNoTracking()
                .Where(w => w.EventId == eventId)
                .OrderBy(w => w.Phase)
                .ThenByDescending(w => w.IsCritical)
                .ThenBy(w => w.DueAt)
                .Select(w => new
                {
                    w.EventWorkItemId, w.EventId, w.Title, w.Description, w.Phase, w.Workstream,
                    w.Status, w.Priority, w.OwnerRole, w.OwnerUserId,
                    ownerName = w.OwnerUser != null ? w.OwnerUser.FullName : null,
                    w.DueAt, w.CompletedAt, w.IsCritical, w.EvidenceReference, w.Notes,
                    w.CreatedAt, w.UpdatedAt,
                    isOverdue = w.DueAt.HasValue && w.DueAt < now &&
                        w.Status != EventWorkStatuses.Complete && w.Status != EventWorkStatuses.Cancelled
                })
                .ToListAsync();

            return Ok(new
            {
                eventInfo,
                summary = new
                {
                    total = items.Count,
                    complete = items.Count(i => i.Status == EventWorkStatuses.Complete),
                    inProgress = items.Count(i => i.Status == EventWorkStatuses.InProgress),
                    blocked = items.Count(i => i.Status == EventWorkStatuses.Blocked),
                    overdue = items.Count(i => i.isOverdue),
                    criticalOpen = items.Count(i => i.IsCritical &&
                        i.Status != EventWorkStatuses.Complete && i.Status != EventWorkStatuses.Cancelled)
                },
                items
            });
        }

        [HttpPost("events/{eventId:int}/initialize")]
        [Authorize(Roles = SystemRoles.SystemAdmin + "," + SystemRoles.EventsTeam)]
        public async Task<IActionResult> Initialize(int eventId)
        {
            var eventItem = await _context.Events.FindAsync(eventId);
            if (eventItem == null) return NotFound(new { message = "Event not found." });

            var existing = await _context.EventWorkItems.Where(w => w.EventId == eventId)
                .Select(w => w.Title).ToListAsync();
            var existingTitles = existing.ToHashSet(StringComparer.OrdinalIgnoreCase);
            var userId = User.GetUserId();
            var now = DateTime.UtcNow;
            var templates = OperatingTemplate(eventItem.StartDate, eventItem.EndDate);
            var additions = templates.Where(t => !existingTitles.Contains(t.Title)).Select(t => new EventWorkItem
            {
                EventId = eventId,
                Title = t.Title,
                Description = t.Description,
                Phase = t.Phase,
                Workstream = t.Workstream,
                OwnerRole = t.OwnerRole,
                Priority = t.Priority,
                IsCritical = t.IsCritical,
                DueAt = t.DueAt,
                CreatedByUserId = userId,
                UpdatedByUserId = userId,
                CreatedAt = now,
                UpdatedAt = now
            }).ToList();
            if (additions.Count == 0) return Ok(new { added = 0, message = "The operating template is already applied." });

            _context.EventWorkItems.AddRange(additions);
            await _context.SaveChangesAsync();
            await _audit.WriteAsync(User, HttpContext, "event_operations.initialize", "Event",
                eventId.ToString(), $"Applied the operating template to {eventItem.EventName}.",
                new { added = additions.Count });
            return Ok(new { added = additions.Count, message = $"{additions.Count} operating work items were created." });
        }

        [HttpPost("events/{eventId:int}/work-items")]
        [Authorize(Roles = SystemRoles.SystemAdmin + "," + SystemRoles.EventsTeam)]
        public async Task<IActionResult> Create(int eventId, EventWorkItemDto dto)
        {
            if (!await _context.Events.AnyAsync(e => e.EventId == eventId))
                return NotFound(new { message = "Event not found." });
            var error = await Validate(dto);
            if (error != null) return BadRequest(new { message = error });

            var item = new EventWorkItem
            {
                EventId = eventId,
                CreatedByUserId = User.GetUserId(),
                CreatedAt = DateTime.UtcNow
            };
            Apply(item, dto, User.GetUserId());
            _context.EventWorkItems.Add(item);
            await _context.SaveChangesAsync();
            await _audit.WriteAsync(User, HttpContext, "event_operations.create", "EventWorkItem",
                item.EventWorkItemId.ToString(), $"Created event work item {item.Title}.",
                new { item.EventId, item.Phase, item.Workstream, item.OwnerRole, item.DueAt });
            return Ok(new { item.EventWorkItemId });
        }

        [HttpPut("work-items/{id:int}")]
        public async Task<IActionResult> Update(int id, EventWorkItemDto dto)
        {
            var item = await _context.EventWorkItems.FindAsync(id);
            if (item == null) return NotFound(new { message = "Work item not found." });
            var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
            if (!User.IsInRole(SystemRoles.SystemAdmin) && !User.IsInRole(SystemRoles.EventsTeam) &&
                !string.Equals(item.OwnerRole, role, StringComparison.OrdinalIgnoreCase))
                return Forbid();

            var error = await Validate(dto);
            if (error != null) return BadRequest(new { message = error });
            var previous = new { item.Status, item.OwnerRole, item.DueAt, item.EvidenceReference };
            Apply(item, dto, User.GetUserId());
            await _context.SaveChangesAsync();
            await _audit.WriteAsync(User, HttpContext, "event_operations.update", "EventWorkItem",
                id.ToString(), $"Updated event work item {item.Title}.",
                new { previous, current = new { item.Status, item.OwnerRole, item.DueAt, item.EvidenceReference } });
            return Ok(new { item.EventWorkItemId, item.Status, item.CompletedAt });
        }

        private async Task<string?> Validate(EventWorkItemDto dto)
        {
            if (!EventWorkPhases.All.Contains(dto.Phase)) return "Unknown event phase.";
            if (!EventWorkStatuses.All.Contains(dto.Status)) return "Unknown work status.";
            if (!EventWorkPriorities.All.Contains(dto.Priority)) return "Unknown priority.";
            if (!SystemRoles.StaffRoles.Contains(dto.OwnerRole)) return "The owner must be a staff role.";
            if (dto.OwnerUserId.HasValue && !await _context.Users.AnyAsync(u =>
                    u.UserId == dto.OwnerUserId && u.IsActive && u.Role == dto.OwnerRole))
                return "The selected owner is not an active user in the responsible role.";
            return null;
        }

        private static void Apply(EventWorkItem item, EventWorkItemDto dto, int userId)
        {
            item.Title = dto.Title.Trim();
            item.Description = dto.Description.Trim();
            item.Phase = dto.Phase;
            item.Workstream = dto.Workstream.Trim();
            item.Status = dto.Status;
            item.Priority = dto.Priority;
            item.OwnerRole = dto.OwnerRole;
            item.OwnerUserId = dto.OwnerUserId;
            item.DueAt = dto.DueAt?.ToUniversalTime();
            item.IsCritical = dto.IsCritical;
            item.EvidenceReference = dto.EvidenceReference.Trim();
            item.Notes = dto.Notes.Trim();
            item.CompletedAt = dto.Status == EventWorkStatuses.Complete
                ? item.CompletedAt ?? DateTime.UtcNow
                : null;
            item.UpdatedByUserId = userId;
            item.UpdatedAt = DateTime.UtcNow;
        }

        private static List<WorkTemplate> OperatingTemplate(DateTime starts, DateTime ends) => new()
        {
            T("Approve event brief and success measures", "Governance", EventWorkPhases.BeforeEvent, SystemRoles.GeneralManager, -90, EventWorkPriorities.High, true, starts, "Confirm purpose, audience, success measures and decision owners."),
            T("Lock budget and approval thresholds", "Finance", EventWorkPhases.BeforeEvent, SystemRoles.Finance, -75, EventWorkPriorities.Critical, true, starts, "Approve budget, delegated authority, ticket pricing and exception thresholds."),
            T("Contract venue and complete accessibility review", "Venue", EventWorkPhases.BeforeEvent, SystemRoles.EventsTeam, -60, EventWorkPriorities.High, true, starts, "Record signed terms, capacity, accessibility, power, internet and venue restrictions."),
            T("Onboard suppliers and collect compliance records", "Suppliers", EventWorkPhases.BeforeEvent, SystemRoles.EventsTeam, -45, EventWorkPriorities.High, false, starts, "Confirm supplier scope, contacts, delivery times, insurance and required compliance evidence."),
            T("Confirm programme, speakers and stage requirements", "Programme", EventWorkPhases.BeforeEvent, SystemRoles.EventsTeam, -30, EventWorkPriorities.High, false, starts, "Lock the run of show, speaker travel, presentation assets and technical cues."),
            T("Plan guest travel, accommodation and transfers", "Hospitality & Travel", EventWorkPhases.BeforeEvent, SystemRoles.EventsTeam, -30, EventWorkPriorities.High, false, starts, "Coordinate arrivals, rooms, dietary needs, transfers and international guest guidance."),
            T("Approve risk, emergency and crowd-safety plan", "Safety & Risk", EventWorkPhases.BeforeEvent, SystemRoles.GeneralManager, -21, EventWorkPriorities.Critical, true, starts, "Document emergency roles, medical response, evacuation, safeguarding and incident escalation."),
            T("Publish attendee information and communication plan", "Communications", EventWorkPhases.BeforeEvent, SystemRoles.EventsTeam, -14, EventWorkPriorities.Normal, false, starts, "Release confirmed venue, schedule, contacts, payment instructions and travel guidance."),
            T("Rehearse ticketing, scanning and mobile check-in", "Admissions", EventWorkPhases.BeforeEvent, SystemRoles.EventsTeam, -2, EventWorkPriorities.Critical, true, starts, "Test QR issuance, duplicate scans, geofence, selfie evidence, offline procedure and escalation."),
            T("Approve event sustainability impact plan", "Sustainability", EventWorkPhases.BeforeEvent, SystemRoles.EventsTeam, -21, EventWorkPriorities.Normal, false, starts, "Set practical social, economic and environmental objectives and supplier expectations."),
            T("Open event command desk and incident log", "Live Operations", EventWorkPhases.EventDay, SystemRoles.EventsTeam, 0, EventWorkPriorities.Critical, true, starts, "Confirm command contacts, decision authority, incident numbering and live handovers."),
            T("Reconcile gate count against issued tickets", "Admissions", EventWorkPhases.EventDay, SystemRoles.CheckInStaff, 0, EventWorkPriorities.High, true, ends, "Reconcile scans, mobile check-ins, exceptions and unresolved duplicate attempts."),
            T("Complete live payment and exception reconciliation", "Finance", EventWorkPhases.EventDay, SystemRoles.Finance, 0, EventWorkPriorities.Critical, true, ends, "Review same-day payments, cash exceptions, overpayments and manual approvals."),
            T("Complete VIP, sponsor and partner hospitality handover", "Hospitality", EventWorkPhases.EventDay, SystemRoles.EventsTeam, 0, EventWorkPriorities.High, false, starts, "Confirm hosts, arrival lists, entitlements, reserved seating and escalation contacts."),
            T("Sign off supplier delivery and venue readiness", "Suppliers", EventWorkPhases.EventDay, SystemRoles.EventsTeam, 0, EventWorkPriorities.High, false, starts, "Record delivery acceptance, defects, substitutions and responsible supplier contacts."),
            T("Close check-in and secure event evidence", "Records", EventWorkPhases.AfterEvent, SystemRoles.EventsTeam, 1, EventWorkPriorities.High, true, ends, "Close admission channels and preserve attendance, incident, selfie and location evidence under policy."),
            T("Reconcile revenue, refunds and non-paid allocations", "Finance", EventWorkPhases.AfterEvent, SystemRoles.Finance, 3, EventWorkPriorities.Critical, true, ends, "Reconcile cash collected, processor settlement, refunds, complimentary, sponsor and partner value."),
            T("Close evaluation and summarize guest experience", "Guest Experience", EventWorkPhases.AfterEvent, SystemRoles.EventsTeam, 7, EventWorkPriorities.Normal, false, ends, "Monitor response rate and summarize experience, recommendation and improvement themes."),
            T("Complete supplier close-out and claims", "Suppliers", EventWorkPhases.AfterEvent, SystemRoles.EventsTeam, 7, EventWorkPriorities.High, false, ends, "Confirm final delivery, defects, credits, outstanding invoices and claims."),
            T("Perform independent assurance review", "Internal Audit", EventWorkPhases.AfterEvent, SystemRoles.InternalAuditor, 10, EventWorkPriorities.High, true, ends, "Review approvals, evidence, financial reconciliation, access and control exceptions independently."),
            T("Approve after-action report and management response", "Governance", EventWorkPhases.AfterEvent, SystemRoles.ManagingDirector, 14, EventWorkPriorities.High, true, ends, "Record lessons, accountable actions, unresolved risks and management sign-off."),
            T("Publish sustainability and event legacy summary", "Sustainability", EventWorkPhases.AfterEvent, SystemRoles.EventsTeam, 14, EventWorkPriorities.Normal, false, ends, "Record environmental, social, economic and community outcomes for continuous improvement.")
        };

        private static WorkTemplate T(string title, string workstream, string phase, string ownerRole,
            int dayOffset, string priority, bool critical, DateTime anchor, string description) =>
            new(title, workstream, phase, ownerRole, anchor.AddDays(dayOffset), priority, critical, description);

        private record WorkTemplate(string Title, string Workstream, string Phase, string OwnerRole,
            DateTime DueAt, string Priority, bool IsCritical, string Description);
    }
}
