using LegacySummit.API.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LegacySummit.API.Controllers
{
    [ApiController]
    [Route("api/health")]
    [AllowAnonymous]
    public class HealthController : ControllerBase
    {
        private readonly AppDbContext _context;

        public HealthController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Get(CancellationToken cancellationToken)
        {
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeout.CancelAfter(TimeSpan.FromSeconds(5));
                if (!await _context.Database.CanConnectAsync(timeout.Token))
                    return StatusCode(StatusCodes.Status503ServiceUnavailable,
                        new { status = "degraded", database = "unavailable", checkedAt = DateTime.UtcNow });

                return Ok(new { status = "healthy", database = "connected", checkedAt = DateTime.UtcNow });
            }
            catch
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    new { status = "degraded", database = "unavailable", checkedAt = DateTime.UtcNow });
            }
        }
    }
}
