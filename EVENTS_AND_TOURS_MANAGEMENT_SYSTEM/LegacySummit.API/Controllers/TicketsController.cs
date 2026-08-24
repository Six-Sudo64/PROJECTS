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
    [Authorize]
    public class TicketsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ITicketTokenService _tokens;
        private readonly IAuditService _audit;

        public TicketsController(AppDbContext context, ITicketTokenService tokens, IAuditService audit)
        {
            _context = context;
            _tokens = tokens;
            _audit = audit;
        }

        [HttpGet("{ticketNumber}")]
        public async Task<IActionResult> Get(string ticketNumber)
        {
            var ticket = await TicketQuery().FirstOrDefaultAsync(t => t.TicketNumber == ticketNumber);
            if (ticket == null) return NotFound(new { message = "Ticket not found." });
            if (!CanView(ticket)) return Forbid();

            return Ok(ToResponse(ticket));
        }

        [HttpGet("{ticketNumber}/qr")]
        public async Task<IActionResult> Qr(string ticketNumber)
        {
            var ticket = await TicketQuery().FirstOrDefaultAsync(t => t.TicketNumber == ticketNumber);
            if (ticket == null) return NotFound();
            if (!CanView(ticket)) return Forbid();
            return File(_tokens.CreateQrPng(ticket), "image/png", $"{ticket.TicketNumber}-qr.png");
        }

        [HttpPost("{ticketNumber}/printed")]
        public async Task<IActionResult> Printed(string ticketNumber)
        {
            var ticket = await TicketQuery().FirstOrDefaultAsync(t => t.TicketNumber == ticketNumber);
            if (ticket == null) return NotFound(new { message = "Ticket not found." });
            if (!CanView(ticket)) return Forbid();
            ticket.PrintCount++;
            await _context.SaveChangesAsync();
            await _audit.WriteAsync(User, HttpContext, "ticket.print", "Ticket", ticket.TicketId.ToString(),
                $"Printed ticket {ticket.TicketNumber}.", new { ticket.PrintCount });
            return Ok(new { ticket.PrintCount });
        }

        [HttpPost("{ticketNumber}/void")]
        [Authorize(Roles = SystemRoles.SystemAdmin + "," + SystemRoles.EventsTeam)]
        public async Task<IActionResult> Void(string ticketNumber, RejectPaymentDto dto)
        {
            var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.TicketNumber == ticketNumber);
            if (ticket == null) return NotFound(new { message = "Ticket not found." });
            if (ticket.Status == TicketStatuses.CheckedIn)
                return BadRequest(new { message = "A checked-in ticket cannot be voided." });
            ticket.Status = TicketStatuses.Void;
            ticket.VoidedAt = DateTime.UtcNow;
            ticket.VoidReason = dto.Reason.Trim();
            await _context.SaveChangesAsync();
            await _audit.WriteAsync(User, HttpContext, "ticket.void", "Ticket", ticket.TicketId.ToString(),
                $"Voided ticket {ticket.TicketNumber}.", new { dto.Reason });
            return Ok(new { ticket.Status });
        }

        private IQueryable<Ticket> TicketQuery() => _context.Tickets
            .Include(t => t.TicketRequest).ThenInclude(r => r.Event)
            .Include(t => t.TicketRequest).ThenInclude(r => r.EventTicketType)
            .Include(t => t.TicketRequest).ThenInclude(r => r.Attendee);

        private bool CanView(Ticket ticket)
        {
            if (ticket.TicketRequest.Attendee.UserId == User.GetUserId()) return true;
            return !User.IsInRole(SystemRoles.Client);
        }

        private object ToResponse(Ticket ticket) => new
        {
            ticket.TicketId, ticket.TicketNumber, ticket.Status, ticket.IssuedAt,
            ticket.CheckedInAt, ticket.SentEmailAt, ticket.SentWhatsAppAt, ticket.PrintCount,
            qrPayload = _tokens.CreatePayload(ticket),
            attendee = new
            {
                ticket.TicketRequest.Attendee.FirstName, ticket.TicketRequest.Attendee.LastName,
                ticket.TicketRequest.Attendee.Email, ticket.TicketRequest.Attendee.Phone,
                ticket.TicketRequest.Attendee.Organization
            },
            eventInfo = new
            {
                ticket.TicketRequest.Event.EventId, ticket.TicketRequest.Event.EventName,
                ticket.TicketRequest.Event.Venue, ticket.TicketRequest.Event.VenueAddress,
                ticket.TicketRequest.Event.VenueLatitude, ticket.TicketRequest.Event.VenueLongitude,
                ticket.TicketRequest.Event.StartDate, ticket.TicketRequest.Event.EndDate,
                ticket.TicketRequest.Event.MobileCheckInEnabled,
                ticket.TicketRequest.Event.MobileCheckInOpenAt,
                ticket.TicketRequest.Event.MobileCheckInCloseAt
            },
            ticketType = new
            {
                ticket.TicketRequest.EventTicketType.Name,
                ticket.TicketRequest.EventTicketType.Benefits
            },
            ticket.TicketRequest.AllocationType,
            ticket.TicketRequest.AmountDue,
            ticket.TicketRequest.Currency
        };
    }
}
