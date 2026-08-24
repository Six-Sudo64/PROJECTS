using LegacySummit.API.Data;
using LegacySummit.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LegacySummit.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = SystemRoles.SystemAdmin + "," + SystemRoles.EventsTeam + "," +
        SystemRoles.Finance + "," + SystemRoles.InternalAuditor + "," +
        SystemRoles.GeneralManager + "," + SystemRoles.ManagingDirector)]
    public class AttendeesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public AttendeesController(AppDbContext context) => _context = context;

        [HttpGet]
        public async Task<IActionResult> GetAttendees()
        {
            var rows = await GetAttendanceRows().ToListAsync();
            var evaluations = await _context.Evaluations.AsNoTracking()
                .Where(e => e.EventId.HasValue && e.AttendeeId.HasValue)
                .Select(e => new EvaluationKey { EventId = e.EventId!.Value, AttendeeId = e.AttendeeId!.Value })
                .ToListAsync();
            return Ok(BuildDirectory(rows, evaluations));
        }

        [HttpGet("registered-profiles")]
        [Authorize(Roles = SystemRoles.SystemAdmin + "," + SystemRoles.EventsTeam + "," + SystemRoles.Finance)]
        public async Task<IActionResult> GetRegisteredProfiles()
        {
            var profiles = await _context.Attendees.AsNoTracking()
                .Where(a => a.UserId.HasValue && a.User != null && a.User.IsActive)
                .OrderBy(a => a.LastName).ThenBy(a => a.FirstName)
                .Select(a => new
                {
                    a.AttendeeId, a.FirstName, a.LastName, a.Email, a.Phone,
                    a.Organization, a.Position, a.Country, a.RegistrationNumber,
                    approvedEvents = _context.EventAttendances.Count(e => e.AttendeeId == a.AttendeeId)
                })
                .ToListAsync();
            return Ok(profiles);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetAttendee(int id)
        {
            var rows = await GetAttendanceRows().Where(a => a.AttendeeId == id).ToListAsync();
            if (rows.Count == 0)
                return NotFound(new { message = "Attendee has no approved event ticket or archived event record." });
            var evaluations = await _context.Evaluations.AsNoTracking()
                .Where(e => e.AttendeeId == id && e.EventId.HasValue)
                .Select(e => new EvaluationKey { EventId = e.EventId!.Value, AttendeeId = id })
                .ToListAsync();
            return Ok(BuildDirectory(rows, evaluations).Single());
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = SystemRoles.SystemAdmin + "," + SystemRoles.EventsTeam)]
        public async Task<IActionResult> UpdateAttendee(int id, [FromBody] Attendee updated)
        {
            if (id != updated.AttendeeId) return BadRequest(new { message = "ID mismatch." });
            var existing = await _context.Attendees.FindAsync(id);
            if (existing == null) return NotFound(new { message = "Attendee not found." });

            existing.FirstName = updated.FirstName;
            existing.LastName = updated.LastName;
            existing.Email = updated.Email;
            existing.Phone = updated.Phone;
            existing.Organization = updated.Organization;
            existing.Position = updated.Position;
            existing.Country = updated.Country;
            existing.Status = updated.Status;
            try
            {
                await _context.SaveChangesAsync();
                return Ok(new { existing.AttendeeId });
            }
            catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("Duplicate entry") == true)
            {
                return BadRequest(new { message = "Email already exists for another attendee." });
            }
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = SystemRoles.SystemAdmin)]
        public async Task<IActionResult> DeleteAttendee(int id)
        {
            var attendee = await _context.Attendees.FindAsync(id);
            if (attendee == null) return NotFound(new { message = "Attendee not found." });
            var hasProtectedHistory = await _context.EventAttendances.AnyAsync(a => a.AttendeeId == id) ||
                await _context.CheckinLogs.AnyAsync(c => c.AttendeeId == id) ||
                await _context.Payments.AnyAsync(p => p.AttendeeId == id);
            if (hasProtectedHistory)
                return BadRequest(new { message = "Attendees with event, check-in or payment history cannot be deleted. Deactivate their user account instead." });
            _context.Attendees.Remove(attendee);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        private IQueryable<AttendanceRow> GetAttendanceRows() => _context.EventAttendances
            .AsNoTracking()
            .Where(a => a.Status != EventAttendanceStatuses.Cancelled)
            .Select(a => new AttendanceRow
            {
                AttendeeId = a.AttendeeId,
                FirstName = a.Attendee.FirstName,
                LastName = a.Attendee.LastName,
                Email = a.Attendee.Email,
                Phone = a.Attendee.Phone,
                Organization = a.Attendee.Organization,
                Position = a.Attendee.Position,
                Country = a.Attendee.Country,
                RegistrationNumber = a.Attendee.RegistrationNumber,
                EventId = a.EventId,
                EventName = a.Event.EventName,
                EventStartDate = a.Event.StartDate,
                Venue = a.Event.Venue,
                TicketType = a.TicketTypeNameSnapshot,
                Status = a.Status,
                RegisteredAt = a.RegisteredAt,
                CheckedInAt = a.CheckedInAt
            });

        private List<AttendeeDirectoryItem> BuildDirectory(IEnumerable<AttendanceRow> rows,
            IEnumerable<EvaluationKey> evaluationRows)
        {
            var evaluationKeys = new HashSet<string>(evaluationRows.Select(e => $"{e.EventId}:{e.AttendeeId}"));
            var canSeeContacts = User.IsInRole(SystemRoles.SystemAdmin) ||
                User.IsInRole(SystemRoles.EventsTeam) || User.IsInRole(SystemRoles.Finance) ||
                User.IsInRole(SystemRoles.InternalAuditor);

            return rows.GroupBy(r => r.AttendeeId).Select(group =>
            {
                var first = group.First();
                var history = group.OrderByDescending(r => r.EventStartDate).Select(r =>
                {
                    var evaluated = evaluationKeys.Contains($"{r.EventId}:{r.AttendeeId}");
                    return new AttendeeEventHistory
                    {
                        EventId = r.EventId,
                        EventName = r.EventName,
                        EventStartDate = r.EventStartDate,
                        Venue = r.Venue,
                        TicketType = r.TicketType,
                        Status = r.Status,
                        RegisteredAt = r.RegisteredAt,
                        CheckedInAt = r.CheckedInAt,
                        EvaluationSubmitted = evaluated
                    };
                }).ToList();
                var points = history.Sum(h =>
                    (h.Status == EventAttendanceStatuses.Attended ? 2 : 1) +
                    (h.TicketType.Equals("VVIP", StringComparison.OrdinalIgnoreCase) ? 2 :
                        h.TicketType.Equals("VIP", StringComparison.OrdinalIgnoreCase) ? 1 : 0) +
                    (h.EvaluationSubmitted ? 1 : 0));

                return new AttendeeDirectoryItem
                {
                    AttendeeId = first.AttendeeId,
                    FirstName = first.FirstName,
                    LastName = first.LastName,
                    Email = canSeeContacts ? first.Email : null,
                    Phone = canSeeContacts ? first.Phone : null,
                    Organization = first.Organization,
                    Position = first.Position,
                    Country = first.Country,
                    RegistrationNumber = first.RegistrationNumber,
                    LoyaltyPoints = points,
                    LoyaltyTier = points >= 7 ? "Platinum" : points >= 4 ? "Golden" : points >= 2 ? "Regular" : "Basic",
                    EventCount = history.Count,
                    AttendedEventCount = history.Count(h => h.Status == EventAttendanceStatuses.Attended),
                    EvaluationsCompleted = history.Count(h => h.EvaluationSubmitted),
                    Events = history
                };
            }).OrderByDescending(a => a.LoyaltyPoints).ThenBy(a => a.LastName).ToList();
        }

        private sealed class AttendanceRow
        {
            public int AttendeeId { get; set; }
            public string? FirstName { get; set; }
            public string? LastName { get; set; }
            public string? Email { get; set; }
            public string? Phone { get; set; }
            public string? Organization { get; set; }
            public string? Position { get; set; }
            public string? Country { get; set; }
            public string? RegistrationNumber { get; set; }
            public int EventId { get; set; }
            public string EventName { get; set; } = string.Empty;
            public DateTime EventStartDate { get; set; }
            public string Venue { get; set; } = string.Empty;
            public string TicketType { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
            public DateTime RegisteredAt { get; set; }
            public DateTime? CheckedInAt { get; set; }
        }

        private sealed class EvaluationKey
        {
            public int EventId { get; set; }
            public int AttendeeId { get; set; }
        }

        private sealed class AttendeeDirectoryItem
        {
            public int AttendeeId { get; set; }
            public string? FirstName { get; set; }
            public string? LastName { get; set; }
            public string? Email { get; set; }
            public string? Phone { get; set; }
            public string? Organization { get; set; }
            public string? Position { get; set; }
            public string? Country { get; set; }
            public string? RegistrationNumber { get; set; }
            public int LoyaltyPoints { get; set; }
            public string LoyaltyTier { get; set; } = "Basic";
            public int EventCount { get; set; }
            public int AttendedEventCount { get; set; }
            public int EvaluationsCompleted { get; set; }
            public List<AttendeeEventHistory> Events { get; set; } = new();
        }

        private sealed class AttendeeEventHistory
        {
            public int EventId { get; set; }
            public string EventName { get; set; } = string.Empty;
            public DateTime EventStartDate { get; set; }
            public string Venue { get; set; } = string.Empty;
            public string TicketType { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
            public DateTime RegisteredAt { get; set; }
            public DateTime? CheckedInAt { get; set; }
            public bool EvaluationSubmitted { get; set; }
        }
    }
}
