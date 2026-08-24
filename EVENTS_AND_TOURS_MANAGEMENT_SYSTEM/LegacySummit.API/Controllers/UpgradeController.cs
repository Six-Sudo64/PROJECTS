using LegacySummit.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LegacySummit.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class UpgradeController : ControllerBase
    {
        [HttpPost("upgrade")]
        public IActionResult Upgrade([FromBody] UpgradeDto dto) =>
            StatusCode(StatusCodes.Status410Gone, new
            {
                message = "Ticket upgrades are paused until event-specific upgrade pricing and payment approval are configured."
            });

        [HttpGet("search")]
        public IActionResult Search([FromQuery] string query) =>
            StatusCode(StatusCodes.Status410Gone, new
            {
                message = "Ticket upgrades are paused until event-specific upgrade pricing and payment approval are configured."
            });
    }
}
