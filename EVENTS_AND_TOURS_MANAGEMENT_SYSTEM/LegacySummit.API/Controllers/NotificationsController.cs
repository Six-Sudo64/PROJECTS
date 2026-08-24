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
        SystemRoles.Finance + "," + SystemRoles.InternalAuditor)]
    public class NotificationsController : ControllerBase
    {
        private readonly AppDbContext _context;
        public NotificationsController(AppDbContext context) => _context = context;

        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] string? status = null) => Ok(await _context.NotificationLogs
            .AsNoTracking()
            .Where(n => string.IsNullOrWhiteSpace(status) || n.Status == status)
            .OrderByDescending(n => n.CreatedAt)
            .Select(n => new
            {
                n.NotificationLogId, n.TicketId, n.TicketRequestId,
                ticketNumber = n.Ticket != null ? n.Ticket.TicketNumber : null,
                requestNumber = n.TicketRequest != null ? n.TicketRequest.RequestNumber : null,
                n.Channel, n.Recipient, n.TemplateName, n.Status,
                n.ProviderMessageId, n.ErrorMessage, n.CreatedAt, n.SentAt
            }).ToListAsync());
    }
}
