namespace LegacySummit.API.Models
{
    public class CheckinLogDto
    {
        public int LogId { get; set; }
        public int AttendeeId { get; set; }
        public int? TicketId { get; set; }
        public int? EventId { get; set; }
        public string TicketNumber { get; set; } = string.Empty;
        public string AttendeeName { get; set; } = string.Empty;
        public string EventName { get; set; } = string.Empty;
        public DateTime CheckInTime { get; set; }
        public string Method { get; set; } = string.Empty;
        public string DeviceInfo { get; set; } = string.Empty;
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }
        public decimal? LocationAccuracyMeters { get; set; }
        public bool? WithinGeofence { get; set; }
        public bool HasSelfie { get; set; }
        public int? CheckedInByUserId { get; set; }
    }
}
