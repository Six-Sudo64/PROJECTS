using Microsoft.AspNetCore.Mvc;
using LegacySummit.API.Models;

namespace LegacySummit.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class RegistrationController : ControllerBase
    {
        [HttpPost("register")]
        public IActionResult Register([FromBody] RegisterDto dto)
        {
            return StatusCode(StatusCodes.Status410Gone, new
            {
                message = "Direct registration is closed. Create a client account, select an event, and request a ticket."
            });
        }
    }
}
