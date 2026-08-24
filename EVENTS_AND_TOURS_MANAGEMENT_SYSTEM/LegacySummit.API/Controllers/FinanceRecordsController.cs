using LegacySummit.API.Data;
using LegacySummit.API.Models;
using LegacySummit.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LegacySummit.API.Controllers
{
    [ApiController]
    [Route("api/finance-records")]
    [Authorize(Roles = SystemRoles.SystemAdmin + "," + SystemRoles.EventsTeam + "," +
        SystemRoles.Finance + "," + SystemRoles.InternalAuditor + "," +
        SystemRoles.GeneralManager + "," + SystemRoles.ManagingDirector)]
    public class FinanceRecordsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IAuditService _audit;

        public FinanceRecordsController(AppDbContext context, IAuditService audit)
        {
            _context = context;
            _audit = audit;
        }

        [HttpGet("contributions")]
        public async Task<IActionResult> Contributions([FromQuery] int? eventId = null) => Ok(await _context.FundingContributions
            .AsNoTracking()
            .Where(f => !eventId.HasValue || f.EventId == eventId)
            .OrderByDescending(f => f.CreatedAt)
            .Select(f => new
            {
                f.FundingContributionId, f.EventId, f.Event.EventName, f.OrganizationName,
                f.ContributorType, f.ContributionKind, f.Description, f.AgreedAmount,
                f.ReceivedAmount, f.Currency, f.Status, f.ReceivedAt, f.CreatedByUserId, f.CreatedAt
            }).ToListAsync());

        [HttpPost("contributions")]
        [Authorize(Roles = SystemRoles.SystemAdmin + "," + SystemRoles.Finance)]
        public async Task<IActionResult> CreateContribution(FundingContributionDto dto)
        {
            if (!await _context.Events.AnyAsync(e => e.EventId == dto.EventId))
                return BadRequest(new { message = "Event not found." });
            if (!new[] { AllocationTypes.Sponsor, AllocationTypes.Partner }.Contains(dto.ContributorType))
                return BadRequest(new { message = "Contributor type must be sponsor or partner." });
            if (dto.ContributionKind != "cash" && dto.ContributionKind != "in_kind")
                return BadRequest(new { message = "Contribution kind must be cash or in_kind." });
            if (dto.ReceivedAmount > dto.AgreedAmount && dto.AgreedAmount > 0)
                return BadRequest(new { message = "Received amount exceeds the agreed amount. Record an approved amendment first." });

            var item = new FundingContribution
            {
                EventId = dto.EventId,
                OrganizationName = dto.OrganizationName.Trim(),
                ContributorType = dto.ContributorType,
                ContributionKind = dto.ContributionKind,
                Description = dto.Description.Trim(),
                AgreedAmount = dto.AgreedAmount,
                ReceivedAmount = dto.ReceivedAmount,
                Currency = dto.Currency.Trim().ToUpperInvariant(),
                Status = dto.Status,
                ReceivedAt = dto.ReceivedAt?.ToUniversalTime(),
                CreatedByUserId = User.GetUserId(),
                CreatedAt = DateTime.UtcNow
            };
            _context.FundingContributions.Add(item);
            await _context.SaveChangesAsync();
            await _audit.WriteAsync(User, HttpContext, "funding.create", "FundingContribution",
                item.FundingContributionId.ToString(), $"Recorded {item.ContributorType} contribution from {item.OrganizationName}.",
                new { item.ContributionKind, item.AgreedAmount, item.ReceivedAmount, item.Currency });
            return Ok(new { item.FundingContributionId });
        }

        [HttpGet("discounts")]
        public async Task<IActionResult> Discounts([FromQuery] int? eventId = null) => Ok(await _context.DiscountCodes
            .AsNoTracking()
            .Where(d => !eventId.HasValue || d.EventId == eventId)
            .OrderByDescending(d => d.CreatedAt)
            .Select(d => new
            {
                d.DiscountCodeId, d.EventId, d.Event.EventName, d.Code, d.DiscountType,
                d.Value, d.UsageLimit, d.TimesUsed, d.StartsAt, d.ExpiresAt,
                d.IsActive, d.Reason, d.CreatedByUserId, d.CreatedAt
            }).ToListAsync());

        [HttpPost("discounts")]
        [Authorize(Roles = SystemRoles.SystemAdmin + "," + SystemRoles.EventsTeam + "," + SystemRoles.Finance)]
        public async Task<IActionResult> CreateDiscount(DiscountCodeDto dto)
        {
            if (dto.DiscountType != "fixed" && dto.DiscountType != "percentage")
                return BadRequest(new { message = "Discount type must be fixed or percentage." });
            if (dto.DiscountType == "percentage" && (dto.Value <= 0 || dto.Value > 100))
                return BadRequest(new { message = "Percentage discount must be between 0 and 100." });
            var code = dto.Code.Trim().ToUpperInvariant();
            if (await _context.DiscountCodes.AnyAsync(d => d.EventId == dto.EventId && d.Code == code))
                return Conflict(new { message = "This discount code already exists for the event." });

            var item = new DiscountCode
            {
                EventId = dto.EventId,
                Code = code,
                DiscountType = dto.DiscountType,
                Value = dto.Value,
                UsageLimit = dto.UsageLimit,
                StartsAt = dto.StartsAt?.ToUniversalTime(),
                ExpiresAt = dto.ExpiresAt?.ToUniversalTime(),
                IsActive = dto.IsActive,
                Reason = dto.Reason.Trim(),
                CreatedByUserId = User.GetUserId(),
                CreatedAt = DateTime.UtcNow
            };
            _context.DiscountCodes.Add(item);
            await _context.SaveChangesAsync();
            await _audit.WriteAsync(User, HttpContext, "discount.create", "DiscountCode",
                item.DiscountCodeId.ToString(), $"Created discount code {item.Code}.",
                new { item.DiscountType, item.Value, item.UsageLimit, item.Reason });
            return Ok(new { item.DiscountCodeId, item.Code });
        }

        [HttpGet("credits")]
        public async Task<IActionResult> Credits([FromQuery] int? attendeeId = null) => Ok(await _context.CreditTransactions
            .AsNoTracking()
            .Where(c => !attendeeId.HasValue || c.AttendeeId == attendeeId)
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new
            {
                c.CreditTransactionId, c.AttendeeId,
                attendeeName = (c.Attendee.FirstName ?? "") + " " + (c.Attendee.LastName ?? ""),
                c.EventId, eventName = c.Event != null ? c.Event.EventName : null,
                c.EntryType, c.Amount, c.Currency, c.Reason, c.Reference,
                c.AuthorizedByUserId, c.CreatedAt, c.ExpiresAt
            }).ToListAsync());

        [HttpPost("credits")]
        [Authorize(Roles = SystemRoles.SystemAdmin + "," + SystemRoles.Finance)]
        public async Task<IActionResult> CreateCredit(CreditTransactionDto dto)
        {
            if (!new[] { "issued", "redeemed", "expired", "adjusted" }.Contains(dto.EntryType))
                return BadRequest(new { message = "Unknown credit entry type." });
            if (dto.Amount <= 0) return BadRequest(new { message = "Credit amount must be greater than zero." });
            if (!await _context.Attendees.AnyAsync(a => a.AttendeeId == dto.AttendeeId))
                return BadRequest(new { message = "Attendee not found." });

            var signedAmount = new[] { "redeemed", "expired" }.Contains(dto.EntryType) ? -dto.Amount : dto.Amount;
            var currentBalance = await _context.CreditTransactions
                .Where(c => c.AttendeeId == dto.AttendeeId && c.Currency == dto.Currency.ToUpper())
                .SumAsync(c => c.Amount);
            if (signedAmount < 0 && currentBalance + signedAmount < 0)
                return BadRequest(new { message = "Credit redemption exceeds the available balance." });

            var item = new CreditTransaction
            {
                AttendeeId = dto.AttendeeId,
                EventId = dto.EventId,
                EntryType = dto.EntryType,
                Amount = signedAmount,
                Currency = dto.Currency.Trim().ToUpperInvariant(),
                Reason = dto.Reason.Trim(),
                Reference = $"CR-{Guid.NewGuid():N}",
                AuthorizedByUserId = User.GetUserId(),
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = dto.ExpiresAt?.ToUniversalTime()
            };
            _context.CreditTransactions.Add(item);
            await _context.SaveChangesAsync();
            await _audit.WriteAsync(User, HttpContext, $"credit.{item.EntryType}", "CreditTransaction",
                item.CreditTransactionId.ToString(), $"Recorded credit {item.EntryType}.",
                new { item.AttendeeId, item.Amount, item.Currency, item.Reason });
            return Ok(new { item.CreditTransactionId, item.Reference, balance = currentBalance + signedAmount });
        }
    }
}
