using LegacySummit.API.Models;
using LegacySummit.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace LegacySummit.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class SupportController : ControllerBase
    {
        private readonly ISupportAssistantService _assistant;
        public SupportController(ISupportAssistantService assistant) => _assistant = assistant;

        [HttpPost("ask")]
        public async Task<IActionResult> Ask(SupportQuestionDto dto, CancellationToken cancellationToken)
        {
            var question = dto.Question.Trim();
            if (question.Length < 2) return BadRequest(new { message = "Enter a support question." });
            var role = User.FindFirstValue(ClaimTypes.Role) ?? SystemRoles.Client;
            return Ok(await _assistant.AskAsync(role, question, cancellationToken));
        }
    }
}
