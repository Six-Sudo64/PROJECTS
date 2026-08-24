using System.ComponentModel.DataAnnotations;

namespace LegacySummit.API.Models
{
    public class CreditTransaction
    {
        [Key]
        public int CreditTransactionId { get; set; }
        public int AttendeeId { get; set; }
        public Attendee Attendee { get; set; } = null!;
        public int? EventId { get; set; }
        public Event? Event { get; set; }
        [MaxLength(20)]
        public string EntryType { get; set; } = "issued";
        public decimal Amount { get; set; }
        [MaxLength(3)]
        public string Currency { get; set; } = "LSL";
        public string Reason { get; set; } = string.Empty;
        public string Reference { get; set; } = string.Empty;
        public int AuthorizedByUserId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ExpiresAt { get; set; }
    }
}
