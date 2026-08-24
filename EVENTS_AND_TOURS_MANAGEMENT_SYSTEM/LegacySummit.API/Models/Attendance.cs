using System;
using System.ComponentModel.DataAnnotations;

namespace LegacySummit.API.Models
{
    public class Attendance
    {
        [Key]
        public int AttendanceId { get; set; }
        public int AttendeeId { get; set; }
        public DateTime CheckInTime { get; set; }
        public string? CheckInLocation { get; set; }   // e.g., "Main Entrance", "VIP Lounge"
        public string? DeviceInfo { get; set; }        // scanner device or browser info

        // Navigation property (optional)
        public Attendee? Attendee { get; set; }
    }
}