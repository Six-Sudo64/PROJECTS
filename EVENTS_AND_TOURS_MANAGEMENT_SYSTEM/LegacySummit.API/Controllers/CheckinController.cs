using LegacySummit.API.Models;
using LegacySummit.API.Data;
using LegacySummit.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LegacySummit.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class CheckinController : ControllerBase
    {
        private const long MaxSelfieBytes = 4 * 1024 * 1024;
        private readonly AppDbContext _context;
        private readonly ICheckinService _checkinService;
        private readonly IAuditService _audit;

        public CheckinController(AppDbContext context, ICheckinService checkinService, IAuditService audit)
        {
            _context = context;
            _checkinService = checkinService;
            _audit = audit;
        }

        [HttpPost("scan")]
        [Authorize(Roles = SystemRoles.SystemAdmin + "," + SystemRoles.EventsTeam + "," + SystemRoles.CheckInStaff)]
        public async Task<IActionResult> Scan(ScanDto dto)
        {
            var value = !string.IsNullOrWhiteSpace(dto.QrData) ? dto.QrData : dto.TicketId;
            if (string.IsNullOrWhiteSpace(value)) return BadRequest(new { message = "Ticket QR data is required." });

            var result = await _checkinService.StaffScanAsync(value, dto.DeviceInfo,
                User.GetUserId(), HttpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty);
            if (result.IsDuplicate)
            {
                await _audit.WriteAsync(User, HttpContext, "checkin.duplicate", "Ticket", result.TicketNumber,
                    result.Message, new { result.EventName, result.CheckedInAt });
                return Conflict(result);
            }
            if (!result.Success)
            {
                await _audit.WriteAsync(User, HttpContext, "checkin.rejected", "Ticket", result.TicketNumber,
                    result.Message);
                return BadRequest(result);
            }

            await _audit.WriteAsync(User, HttpContext, "checkin.staff", "Ticket", result.TicketNumber,
                result.Message, new { result.EventName, result.TicketType });
            return Ok(result);
        }

        [HttpPost("mobile")]
        [Authorize(Roles = SystemRoles.Client)]
        [RequestSizeLimit(MaxSelfieBytes + 1024 * 512)]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> Mobile([FromForm] MobileCheckinSubmissionDto dto)
        {
            var selfie = dto.Selfie;
            if (selfie == null || selfie.Length == 0)
                return BadRequest(new { message = "A live selfie is required." });
            if (selfie.Length > MaxSelfieBytes)
                return BadRequest(new { message = "Selfie must not exceed 4 MB." });
            if (selfie.ContentType != "image/jpeg" && selfie.ContentType != "image/png")
                return BadRequest(new { message = "Selfie must be a JPG or PNG image." });

            await using var memory = new MemoryStream();
            await selfie.CopyToAsync(memory);
            var selfieBytes = memory.ToArray();
            if (!UploadSignatureValidator.Matches(selfieBytes, selfie.ContentType))
                return BadRequest(new { message = "Selfie content does not match its image type." });
            var result = await _checkinService.MobileCheckInAsync(dto.QrPayload, dto.Method,
                selfieBytes, selfie.ContentType, dto.Latitude, dto.Longitude, dto.AccuracyMeters,
                dto.DeviceInfo, User.GetUserId(), HttpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty);
            if (result.IsDuplicate)
            {
                await _audit.WriteAsync(User, HttpContext, "checkin.mobile_duplicate", "Ticket", result.TicketNumber,
                    result.Message, new { result.EventName, result.CheckedInAt });
                return Conflict(result);
            }
            if (!result.Success)
            {
                await _audit.WriteAsync(User, HttpContext, "checkin.mobile_rejected", "Ticket", result.TicketNumber,
                    result.Message, new { dto.Method });
                return BadRequest(result);
            }

            await _audit.WriteAsync(User, HttpContext, "checkin.mobile", "Ticket", result.TicketNumber,
                result.Message, new { result.Method, result.DistanceFromVenueMeters });
            return Ok(result);
        }

        [HttpGet("logs")]
        [Authorize(Roles = SystemRoles.SystemAdmin + "," + SystemRoles.EventsTeam + "," +
            SystemRoles.CheckInStaff + "," + SystemRoles.InternalAuditor + "," +
            SystemRoles.GeneralManager + "," + SystemRoles.ManagingDirector)]
        public async Task<IActionResult> GetLogs() => Ok(await _checkinService.GetCheckinLogsAsync());

        [HttpGet("logs/{id:int}/selfie")]
        [Authorize(Roles = SystemRoles.SystemAdmin + "," + SystemRoles.EventsTeam + "," +
            SystemRoles.InternalAuditor + "," + SystemRoles.GeneralManager + "," + SystemRoles.ManagingDirector)]
        public async Task<IActionResult> GetSelfie(int id)
        {
            var evidence = await _context.CheckinLogs.AsNoTracking()
                .Where(c => c.LogId == id)
                .Select(c => new { c.SelfieData, c.SelfieContentType, c.TicketId })
                .FirstOrDefaultAsync();
            if (evidence?.SelfieData == null || evidence.SelfieData.Length == 0)
                return NotFound(new { message = "No selfie evidence is stored for this check-in." });

            await _audit.WriteAsync(User, HttpContext, "checkin.selfie_view", "CheckinLog", id.ToString(),
                "Viewed protected check-in selfie evidence.", new { evidence.TicketId });
            return File(evidence.SelfieData, evidence.SelfieContentType ?? "image/jpeg");
        }
    }
}
