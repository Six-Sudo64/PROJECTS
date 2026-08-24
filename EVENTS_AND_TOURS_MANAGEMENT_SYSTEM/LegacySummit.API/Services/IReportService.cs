using LegacySummit.API.Models;

namespace LegacySummit.API.Services
{
    public interface IReportService
    {
        Task<object> GetDashboardMetricsAsync(int? eventId = null);
        Task<object> GetRevenueReportAsync(int? eventId = null);
        Task<List<Attendee>> GetRegistrationReportAsync();
        Task<List<Attendee>> GetAttendanceReportAsync();
    }
}
