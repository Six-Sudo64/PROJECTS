namespace LegacySummit.API.Models
{
    public class CheckinOutcome
    {
        public bool Success { get; set; }
        public bool IsDuplicate { get; set; }
        public string Message { get; set; } = string.Empty;
        public string TicketNumber { get; set; } = string.Empty;
        public string AttendeeName { get; set; } = string.Empty;
        public string EventName { get; set; } = string.Empty;
        public string TicketType { get; set; } = string.Empty;
        public string Method { get; set; } = string.Empty;
        public DateTime? CheckedInAt { get; set; }
        public decimal? DistanceFromVenueMeters { get; set; }
    }
}
