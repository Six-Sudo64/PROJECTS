using LegacySummit.API.Data;
using LegacySummit.API.Models;
using LegacySummit.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace LegacySummit.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SystemConfigurationController : ControllerBase
    {
        private const string PublicProfileKey = "public.profile";
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly IAuditService _audit;

        public SystemConfigurationController(AppDbContext context, IConfiguration configuration, IAuditService audit)
        {
            _context = context;
            _configuration = configuration;
            _audit = audit;
        }

        [HttpGet("public")]
        [AllowAnonymous]
        public async Task<IActionResult> PublicProfile() => Ok(await LoadPublicProfile());

        [HttpGet]
        [Authorize(Roles = SystemRoles.SystemAdmin)]
        public async Task<IActionResult> GetConfiguration()
        {
            var profile = await LoadPublicProfile();
            var legacy = await _context.Events.AsNoTracking()
                .Where(e => e.IsLegacyArchive)
                .Select(e => new
                {
                    e.EventId, e.EventName, e.StartDate,
                    attendees = e.Attendances.Count,
                    attended = e.Attendances.Count(a => a.Status == EventAttendanceStatuses.Attended),
                    checkinEvidence = _context.CheckinLogs.Count(c => c.EventId == e.EventId),
                    externalScans = e.ExternalScans.Count,
                    evaluations = e.Evaluations.Count
                })
                .FirstOrDefaultAsync();
            return Ok(new
            {
                publicProfile = profile,
                integrations = new
                {
                    aiAssistant = !string.IsNullOrWhiteSpace(_configuration["OpenAI:ApiKey"]),
                    emailDelivery = _configuration.GetValue<bool>("Messaging:EmailConfigured"),
                    whatsappDelivery = _configuration.GetValue<bool>("Messaging:WhatsAppConfigured"),
                    automatedPayments = _configuration.GetValue<bool>("Payments:ProviderConfigured")
                },
                legacyArchive = legacy,
                roleAccess = RoleAccess()
            });
        }

        [HttpPut("public-profile")]
        [Authorize(Roles = SystemRoles.SystemAdmin)]
        public async Task<IActionResult> UpdatePublicProfile(PublicSystemProfileDto dto)
        {
            dto.BusinessName = dto.BusinessName.Trim();
            dto.HospitalityBrand = dto.HospitalityBrand.Trim();
            dto.Countries = Clean(dto.Countries);
            dto.Organizations = Clean(dto.Organizations);
            dto.Positions = Clean(dto.Positions);
            dto.SystemSupportPhone = dto.SystemSupportPhone.Trim();
            dto.SystemSupportEmail = dto.SystemSupportEmail.Trim();
            dto.EventEnquiriesPhone = dto.EventEnquiriesPhone.Trim();
            dto.EventEnquiriesEmail = dto.EventEnquiriesEmail.Trim();
            if (string.IsNullOrWhiteSpace(dto.BusinessName) || dto.Countries.Count == 0 ||
                dto.Organizations.Count == 0 || dto.Positions.Count == 0 ||
                string.IsNullOrWhiteSpace(dto.SystemSupportPhone) || string.IsNullOrWhiteSpace(dto.SystemSupportEmail) ||
                string.IsNullOrWhiteSpace(dto.EventEnquiriesPhone) || string.IsNullOrWhiteSpace(dto.EventEnquiriesEmail))
                return BadRequest(new { message = "Business name, both contact groups and registration option lists are required." });

            var setting = await _context.SystemSettings.FirstOrDefaultAsync(s => s.Key == PublicProfileKey);
            if (setting == null)
            {
                setting = new SystemSetting { Key = PublicProfileKey, Description = "Public registration, event enquiries and technical support profile." };
                _context.SystemSettings.Add(setting);
            }
            setting.ValueJson = JsonSerializer.Serialize(dto);
            setting.UpdatedByUserId = User.GetUserId();
            setting.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            await _audit.WriteAsync(User, HttpContext, "configuration.update", "SystemSetting",
                setting.SystemSettingId.ToString(), "Updated registration, event enquiries and system support configuration.");
            return Ok(new { message = "Configuration saved. Event enquiries and system support now use their assigned contacts." });
        }

        private async Task<PublicSystemProfileDto> LoadPublicProfile()
        {
            var json = await _context.SystemSettings.AsNoTracking()
                .Where(s => s.Key == PublicProfileKey)
                .Select(s => s.ValueJson)
                .FirstOrDefaultAsync();
            if (!string.IsNullOrWhiteSpace(json))
            {
                try
                {
                    var saved = JsonSerializer.Deserialize<PublicSystemProfileDto>(json,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    if (saved != null) return saved;
                }
                catch (JsonException) { }
            }
            return Defaults();
        }

        private static List<string> Clean(IEnumerable<string>? values) => (values ?? Array.Empty<string>())
            .Select(v => v.Trim()).Where(v => v.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        private static PublicSystemProfileDto Defaults() => new()
        {
            Countries = new List<string>
            {
                "Lesotho", "South Africa", "Botswana", "Eswatini", "Namibia", "Zimbabwe", "Zambia", "Mozambique",
                "Angola", "Malawi", "Tanzania", "Kenya", "Uganda", "Rwanda", "Burundi", "Democratic Republic of the Congo",
                "Republic of the Congo", "Mauritius", "Seychelles", "Madagascar", "Nigeria", "Ghana", "Ethiopia", "Egypt",
                "Morocco", "Algeria", "Tunisia", "Senegal", "Cote d'Ivoire", "Cameroon", "United Kingdom", "Ireland",
                "United States", "Canada", "Australia", "New Zealand", "India", "China", "Japan", "Germany", "France",
                "Netherlands", "Belgium", "Switzerland", "Italy", "Spain", "Portugal", "Sweden", "Norway", "Denmark",
                "Finland", "United Arab Emirates", "Saudi Arabia", "Qatar", "Singapore", "Malaysia", "Brazil", "Other"
            },
            Organizations = new List<string>
            {
                "Private company", "Government / public service", "NGO / nonprofit", "Academic institution",
                "Professional association", "Entrepreneur / startup", "Self-employed", "Student / learner",
                "Sponsor / partner", "Not currently affiliated", "Other"
            },
            Positions = new List<string>
            {
                "Founder / owner", "Chairperson / board member", "Chief executive / managing director", "Director",
                "General manager", "Senior manager", "Manager", "Team lead / supervisor", "Professional / specialist",
                "Consultant", "Government official", "Academic / educator", "Student / learner", "Retired", "Other"
            }
        };

        private static object RoleAccess() => new[]
        {
            new { role = SystemRoles.SystemAdmin, responsibility = "Identity, permissions, integrations, configuration and system oversight", access = "All modules; audited emergency intervention" },
            new { role = SystemRoles.EventsTeam, responsibility = "Plan, publish and operate events from venue setup through post-event closure", access = "Events, attendees, check-in, communication and operational reports" },
            new { role = SystemRoles.Finance, responsibility = "Payment verification, reconciliation, refunds and ticket purchase approvals", access = "Finance, approval evidence, attendees and financial reports" },
            new { role = SystemRoles.InternalAuditor, responsibility = "Independent assurance before, during and after each event", access = "Read-only operational and financial records, evidence and audit trail" },
            new { role = SystemRoles.GeneralManager, responsibility = "Delivery oversight, risk, budget and exception decisions", access = "Executive dashboard, events, approvals and reports" },
            new { role = SystemRoles.ManagingDirector, responsibility = "Portfolio strategy, sponsorship governance and high-value decisions", access = "Executive dashboard, events, approvals and reports" },
            new { role = SystemRoles.CheckInStaff, responsibility = "Admission and attendee assistance at assigned events", access = "Check-in operations only; no finance or exports" },
            new { role = SystemRoles.Client, responsibility = "Manage own event journey", access = "Own profile, requests, payments, tickets, check-in and evaluations" }
        };
    }
}
