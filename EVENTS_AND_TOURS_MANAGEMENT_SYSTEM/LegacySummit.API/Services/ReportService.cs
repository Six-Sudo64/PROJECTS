using LegacySummit.API.Data;
using LegacySummit.API.Models;
using Microsoft.EntityFrameworkCore;

namespace LegacySummit.API.Services
{
    public class ReportService : IReportService
    {
        private readonly AppDbContext _context;

        public ReportService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<object> GetDashboardMetricsAsync(int? eventId = null)
        {
            var requestQuery = _context.TicketRequests.AsNoTracking()
                .Where(r => !eventId.HasValue || r.EventId == eventId.Value);
            var attendanceQuery = _context.EventAttendances.AsNoTracking()
                .Where(a => !eventId.HasValue || a.EventId == eventId.Value);

            var totalRequests = await attendanceQuery.CountAsync(a => a.Status != EventAttendanceStatuses.Cancelled);
            var issuedTickets = totalRequests;
            var checkedIn = await attendanceQuery.CountAsync(a => a.Status == EventAttendanceStatuses.Attended);
            var pendingApprovals = await requestQuery.CountAsync(r =>
                r.Status == TicketRequestStatuses.PendingApproval ||
                r.Status == TicketRequestStatuses.PaymentSubmitted ||
                r.Status == TicketRequestStatuses.OverpaidReview);
            var attendees = await attendanceQuery.Select(a => a.AttendeeId).Distinct().CountAsync();
            var revenue = await BuildRevenue(eventId);

            return new
            {
                totalReg = totalRequests,
                totalRequests,
                attendees,
                issuedTickets,
                totalCheckedIn = checkedIn,
                checkedIn,
                pendingApprovals,
                attendanceRate = issuedTickets > 0 ? Math.Round(checkedIn * 100m / issuedTickets, 1) : 0,
                revenue = revenue.Count == 1 ? revenue[0].NetSettled : 0,
                revenueCurrency = revenue.Count == 1 ? revenue[0].Currency : null,
                revenueByCurrency = revenue
            };
        }

        public async Task<object> GetRevenueReportAsync(int? eventId = null)
        {
            var revenue = await BuildRevenue(eventId);
            return new
            {
                generatedAt = DateTime.UtcNow,
                eventId,
                currencies = revenue,
                note = revenue.Count > 1
                    ? "Currencies are intentionally reported separately and are not added without an approved exchange rate."
                    : "Revenue is based on approved payment and allocation records, not registration list prices."
            };
        }

        public async Task<List<Attendee>> GetRegistrationReportAsync() => await _context.Attendees
            .AsNoTracking()
            .Include(a => a.AttendeeType)
            .OrderByDescending(a => a.RegistrationDate)
            .ToListAsync();

        public async Task<List<Attendee>> GetAttendanceReportAsync() => await _context.Attendees
            .AsNoTracking()
            .Include(a => a.AttendeeType)
            .Where(a => a.Status == "checked_in")
            .OrderByDescending(a => a.CheckInTime)
            .ToListAsync();

        private async Task<List<RevenueCurrencySummary>> BuildRevenue(int? eventId)
        {
            var requests = await _context.TicketRequests.AsNoTracking()
                .Where(r => (!eventId.HasValue || r.EventId == eventId.Value) &&
                    (r.Status == TicketRequestStatuses.Approved ||
                     r.Status == TicketRequestStatuses.TicketIssued ||
                     r.Status == TicketRequestStatuses.CheckedIn ||
                     r.Status == TicketRequestStatuses.Refunded))
                .Select(r => new
                {
                    r.Currency, r.AllocationType, r.ListPrice, r.DiscountAmount,
                    r.CreditAmount, r.TaxAmount, r.CustomerFeeAmount, r.AmountDue
                })
                .ToListAsync();

            var payments = await _context.Payments.AsNoTracking()
                .Where(p => (!eventId.HasValue || (p.TicketRequest != null && p.TicketRequest.EventId == eventId.Value)) &&
                    (p.Status == PaymentStatuses.Approved || p.Status == PaymentStatuses.Refunded ||
                     p.Status == PaymentStatuses.Chargeback))
                .Select(p => new
                {
                    p.Currency, p.Amount, p.ProcessingFee, p.RefundedAmount,
                    p.ChargebackAmount, p.NetSettledAmount
                })
                .ToListAsync();

            var outstanding = await _context.TicketRequests.AsNoTracking()
                .Where(r => (!eventId.HasValue || r.EventId == eventId.Value) &&
                    r.AllocationType == AllocationTypes.Paid &&
                    r.Status != TicketRequestStatuses.Cancelled &&
                    r.Status != TicketRequestStatuses.Expired &&
                    r.Status != TicketRequestStatuses.Rejected &&
                    r.Status != TicketRequestStatuses.Refunded &&
                    r.Status != TicketRequestStatuses.CheckedIn &&
                    r.Status != TicketRequestStatuses.TicketIssued)
                .Select(r => new
                {
                    r.Currency,
                    r.AmountDue,
                    Submitted = r.Payments
                        .Where(p => p.Status != PaymentStatuses.Rejected &&
                            p.Status != PaymentStatuses.Refunded && p.Status != PaymentStatuses.Chargeback)
                        .Sum(p => p.Amount - p.RefundedAmount - p.ChargebackAmount)
                })
                .ToListAsync();

            var contributions = await _context.FundingContributions.AsNoTracking()
                .Where(f => !eventId.HasValue || f.EventId == eventId.Value)
                .Select(f => new { f.Currency, f.ContributorType, f.ContributionKind, f.ReceivedAmount })
                .ToListAsync();

            var currencies = requests.Select(r => r.Currency)
                .Concat(payments.Select(p => p.Currency))
                .Concat(outstanding.Select(o => o.Currency))
                .Concat(contributions.Select(c => c.Currency))
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(c => c)
                .ToList();

            return currencies.Select(currency =>
            {
                var requestRows = requests.Where(r => r.Currency.Equals(currency, StringComparison.OrdinalIgnoreCase)).ToList();
                var paymentRows = payments.Where(p => p.Currency.Equals(currency, StringComparison.OrdinalIgnoreCase)).ToList();
                var fundingRows = contributions.Where(f => f.Currency.Equals(currency, StringComparison.OrdinalIgnoreCase)).ToList();
                return new RevenueCurrencySummary
                {
                    Currency = currency,
                    TicketListValue = requestRows.Sum(r => r.ListPrice),
                    Discounts = requestRows.Where(r => r.AllocationType == AllocationTypes.Paid).Sum(r => r.DiscountAmount),
                    CreditsRedeemed = requestRows.Sum(r => r.CreditAmount),
                    ComplimentaryFaceValue = requestRows.Where(r => r.AllocationType == AllocationTypes.Complimentary).Sum(r => r.ListPrice),
                    SponsorTicketFaceValue = requestRows.Where(r => r.AllocationType == AllocationTypes.Sponsor).Sum(r => r.ListPrice),
                    PartnerTicketFaceValue = requestRows.Where(r => r.AllocationType == AllocationTypes.Partner).Sum(r => r.ListPrice),
                    NetTicketSales = requestRows.Where(r => r.AllocationType == AllocationTypes.Paid).Sum(r => r.AmountDue),
                    CashCollected = paymentRows.Sum(p => p.Amount),
                    ProcessingFees = paymentRows.Sum(p => p.ProcessingFee),
                    Refunds = paymentRows.Sum(p => p.RefundedAmount),
                    Chargebacks = paymentRows.Sum(p => p.ChargebackAmount),
                    NetSettled = paymentRows.Sum(p => p.NetSettledAmount),
                    TaxCollected = requestRows.Sum(r => r.TaxAmount),
                    CustomerFees = requestRows.Sum(r => r.CustomerFeeAmount),
                    Outstanding = outstanding.Where(o => o.Currency.Equals(currency, StringComparison.OrdinalIgnoreCase))
                        .Sum(o => Math.Max(0, o.AmountDue - o.Submitted)),
                    SponsorCash = fundingRows.Where(f => f.ContributorType == AllocationTypes.Sponsor && f.ContributionKind == "cash").Sum(f => f.ReceivedAmount),
                    PartnerCash = fundingRows.Where(f => f.ContributorType == AllocationTypes.Partner && f.ContributionKind == "cash").Sum(f => f.ReceivedAmount),
                    InKindValue = fundingRows.Where(f => f.ContributionKind == "in_kind").Sum(f => f.ReceivedAmount)
                };
            }).ToList();
        }

        private sealed class RevenueCurrencySummary
        {
            public string Currency { get; set; } = string.Empty;
            public decimal TicketListValue { get; set; }
            public decimal Discounts { get; set; }
            public decimal CreditsRedeemed { get; set; }
            public decimal ComplimentaryFaceValue { get; set; }
            public decimal SponsorTicketFaceValue { get; set; }
            public decimal PartnerTicketFaceValue { get; set; }
            public decimal NetTicketSales { get; set; }
            public decimal CashCollected { get; set; }
            public decimal ProcessingFees { get; set; }
            public decimal Refunds { get; set; }
            public decimal Chargebacks { get; set; }
            public decimal NetSettled { get; set; }
            public decimal TaxCollected { get; set; }
            public decimal CustomerFees { get; set; }
            public decimal Outstanding { get; set; }
            public decimal SponsorCash { get; set; }
            public decimal PartnerCash { get; set; }
            public decimal InKindValue { get; set; }
        }
    }
}
