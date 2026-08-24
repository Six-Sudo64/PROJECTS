namespace LegacySummit.API.Models
{
    public class RegisterDto
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Organization { get; set; } = string.Empty;
        public string Position { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;
        public int AttendeeTypeId { get; set; }
        public string? TicketId { get; set; }
        public bool SkipEmail { get; set; }
        public string? AgeGroup { get; set; }
        public string? Gender { get; set; }
        public List<string>? HearAbout { get; set; }    // Array of selected checkboxes
        public string? Expectations { get; set; }
    }
}
