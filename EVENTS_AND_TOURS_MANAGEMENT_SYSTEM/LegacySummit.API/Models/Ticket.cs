using System.ComponentModel.DataAnnotations;

namespace LegacySummit.API.Models
{
    public class Ticket
    {
        [Key]
        public int TicketId { get; set; }
        public int TicketRequestId { get; set; }
        public TicketRequest TicketRequest { get; set; } = null!;

        [MaxLength(40)]
        public string TicketNumber { get; set; } = string.Empty;
        [MaxLength(20)]
        public string Status { get; set; } = TicketStatuses.Issued;
        public int QrVersion { get; set; } = 1;
        public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
        public DateTime? CheckedInAt { get; set; }
        public DateTime? SentEmailAt { get; set; }
        public DateTime? SentWhatsAppAt { get; set; }
        public int PrintCount { get; set; }
        public DateTime? VoidedAt { get; set; }
        public string VoidReason { get; set; } = string.Empty;
    }
}
