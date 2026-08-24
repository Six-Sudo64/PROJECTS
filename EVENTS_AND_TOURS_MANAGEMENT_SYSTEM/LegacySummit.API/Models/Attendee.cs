using System.ComponentModel.DataAnnotations;

namespace LegacySummit.API.Models
{
    public class Attendee
    {
        [Key]
        public int AttendeeId { get; set; }
        public int? UserId { get; set; }
        public User? User { get; set; }
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Organization { get; set; }
        public string? Position { get; set; }
        public string? Country { get; set; }
        public int AttendeeTypeId { get; set; }

        public AttendeeType? AttendeeType { get; set; }
        public string? RegistrationNumber { get; set; }
        public string? QrCode { get; set; }  // base64 or path
        public string? Status { get; set; }
        public DateTime RegistrationDate { get; set; }
        public DateTime? CheckInTime { get; set; }

        // ===== NEW FIELDS =====
        public string? AgeGroup { get; set; }          // e.g., "18-25", "26-35"
        public string? Gender { get; set; }            // "Male", "Female", "Other", "Prefer not to say"
        public string? HearAbout { get; set; }         // Stored as comma‑separated string (or JSON)
        public string? Expectations { get; set; }      // What they expect to gain

        public ICollection<EventAttendance> EventAttendances { get; set; } = new List<EventAttendance>();
        public ICollection<Evaluation> Evaluations { get; set; } = new List<Evaluation>();
    }
}
