using System.ComponentModel.DataAnnotations;

namespace LegacySummit.API.Models
{
    public class NotificationLog
    {
        [Key]
        public long NotificationLogId { get; set; }
        public int? TicketId { get; set; }
        public Ticket? Ticket { get; set; }
        public int? TicketRequestId { get; set; }
        public TicketRequest? TicketRequest { get; set; }
        [MaxLength(20)]
        public string Channel { get; set; } = "email";
        public string Recipient { get; set; } = string.Empty;
        public string TemplateName { get; set; } = string.Empty;
        [MaxLength(20)]
        public string Status { get; set; } = "pending_configuration";
        public string ProviderMessageId { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? SentAt { get; set; }
    }
}
