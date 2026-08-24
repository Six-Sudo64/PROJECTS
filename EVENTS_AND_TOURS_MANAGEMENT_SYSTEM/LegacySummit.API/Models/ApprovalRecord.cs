using System.ComponentModel.DataAnnotations;

namespace LegacySummit.API.Models
{
    public class ApprovalRecord
    {
        [Key]
        public int ApprovalRecordId { get; set; }
        public int TicketRequestId { get; set; }
        public TicketRequest TicketRequest { get; set; } = null!;
        public int? PaymentId { get; set; }
        public Payment? Payment { get; set; }
        public int ActorUserId { get; set; }
        public User ActorUser { get; set; } = null!;
        [MaxLength(20)]
        public string Decision { get; set; } = "approved";
        public int ApprovalLevel { get; set; } = 1;
        public string Notes { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
