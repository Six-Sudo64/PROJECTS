using LegacySummit.API.Models;
using LegacySummit.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LegacySummit.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = SystemRoles.SystemAdmin + "," + SystemRoles.EventsTeam + "," +
        SystemRoles.Finance + "," + SystemRoles.InternalAuditor + "," +
        SystemRoles.GeneralManager + "," + SystemRoles.ManagingDirector)]
    public class ReportsController : ControllerBase
    {
        private readonly IReportService _reportService;
        public ReportsController(IReportService reportService) => _reportService = reportService;

        [HttpGet("dashboard")]
        public async Task<IActionResult> GetDashboardMetrics([FromQuery] int? eventId = null) =>
            Ok(await _reportService.GetDashboardMetricsAsync(eventId));

        [HttpGet("revenue")]
        public async Task<IActionResult> GetRevenue([FromQuery] int? eventId = null) =>
            Ok(await _reportService.GetRevenueReportAsync(eventId));

        [HttpGet("registrations")]
        public async Task<IActionResult> GetRegistrations() => Ok(await _reportService.GetRegistrationReportAsync());

        [HttpGet("attendance")]
        public async Task<IActionResult> GetAttendance() => Ok(await _reportService.GetAttendanceReportAsync());
    }
}
