using System.ComponentModel.DataAnnotations;

namespace LegacySummit.API.Models
{
    public class CheckinLog
    {
        [Key]
        public int LogId { get; set; }
        public int AttendeeId { get; set; }
        public Attendee Attendee { get; set; } = null!;
        public int? TicketId { get; set; }
        public Ticket? Ticket { get; set; }
        public int? EventId { get; set; }
        public Event? Event { get; set; }
        public DateTime CheckInTime { get; set; } = DateTime.UtcNow;
        public string DeviceInfo { get; set; } = string.Empty;

        [MaxLength(40)]
        public string Method { get; set; } = "staff_scan";

        public int? CheckedInByUserId { get; set; }
        [MaxLength(64)]
        public string IpAddress { get; set; } = string.Empty;
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }
        public decimal? LocationAccuracyMeters { get; set; }
        public bool? WithinGeofence { get; set; }
        public byte[]? SelfieData { get; set; }
        [MaxLength(100)]
        public string? SelfieContentType { get; set; }
        [MaxLength(64)]
        public string? SelfieSha256 { get; set; }
    }
}
