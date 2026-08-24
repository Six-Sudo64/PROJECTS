using LegacySummit.API.Data;
using LegacySummit.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LegacySummit.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = SystemRoles.SystemAdmin + "," + SystemRoles.InternalAuditor + "," +
        SystemRoles.GeneralManager + "," + SystemRoles.ManagingDirector + "," + SystemRoles.Finance)]
    public class AuditController : ControllerBase
    {
        private readonly AppDbContext _context;
        public AuditController(AppDbContext context) => _context = context;

        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] string? action = null,
            [FromQuery] string? entityType = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 200);
            var query = _context.AuditLogs.AsNoTracking()
                .Where(a => (string.IsNullOrWhiteSpace(action) || a.Action.Contains(action)) &&
                            (string.IsNullOrWhiteSpace(entityType) || a.EntityType == entityType));
            var total = await query.CountAsync();
            var items = await query.OrderByDescending(a => a.CreatedAt)
                .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
            return Ok(new { total, page, pageSize, items });
        }
    }
}
