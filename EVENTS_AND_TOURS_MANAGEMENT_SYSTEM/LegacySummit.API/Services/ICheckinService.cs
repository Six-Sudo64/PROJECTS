using LegacySummit.API.Models;

namespace LegacySummit.API.Services
{
    public interface ICheckinService
    {
        Task<CheckinOutcome> StaffScanAsync(string qrOrTicketNumber, string deviceInfo,
            int staffUserId, string ipAddress);
        Task<CheckinOutcome> MobileCheckInAsync(string qrPayload, string method,
            byte[] selfieData, string selfieContentType, decimal latitude, decimal longitude,
            decimal accuracyMeters, string deviceInfo, int clientUserId, string ipAddress);
        Task<List<CheckinLogDto>> GetCheckinLogsAsync();
    }
}
