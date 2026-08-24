using System.ComponentModel.DataAnnotations;

namespace LegacySummit.API.Models
{
    public class EventAttendance
    {
        [Key]
        public int EventAttendanceId { get; set; }
        public int EventId { get; set; }
        public Event Event { get; set; } = null!;
        public int AttendeeId { get; set; }
        public Attendee Attendee { get; set; } = null!;
        public int? EventTicketTypeId { get; set; }
        public EventTicketType? EventTicketType { get; set; }
        public int? TicketId { get; set; }
        public Ticket? Ticket { get; set; }

        [MaxLength(80)]
        public string TicketTypeNameSnapshot { get; set; } = string.Empty;
        [MaxLength(24)]
        public string Status { get; set; } = EventAttendanceStatuses.Approved;
        [MaxLength(32)]
        public string Source { get; set; } = EventAttendanceSources.ApprovedTicket;
        public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;
        public DateTime? ApprovedAt { get; set; }
        public DateTime? CheckedInAt { get; set; }
    }
}
