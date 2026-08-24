using System.ComponentModel.DataAnnotations;

namespace LegacySummit.API.Models
{
    public class Payment
    {
        [Key]
        public int PaymentId { get; set; }
        public int AttendeeId { get; set; }
        public Attendee Attendee { get; set; } = null!;
        public int? TicketRequestId { get; set; }
        public TicketRequest? TicketRequest { get; set; }
        public int? EventPaymentMethodId { get; set; }
        public EventPaymentMethod? EventPaymentMethod { get; set; }

        public decimal Amount { get; set; }
        public decimal AmountDue { get; set; }
        public decimal ProcessingFee { get; set; }
        public decimal RefundedAmount { get; set; }
        public decimal ChargebackAmount { get; set; }
        public decimal NetSettledAmount { get; set; }

        [MaxLength(3)]
        public string Currency { get; set; } = "LSL";

        [MaxLength(40)]
        public string PaymentMethod { get; set; } = string.Empty;

        [MaxLength(100)]
        public string TransactionRef { get; set; } = string.Empty;

        [MaxLength(160)]
        public string? ProviderTransactionId { get; set; }

        [MaxLength(40)]
        public string Status { get; set; } = PaymentStatuses.Pending;

        public DateTime PaymentDate { get; set; } = DateTime.UtcNow;
        public DateTime? PaidAt { get; set; }
        public DateTime? VerifiedAt { get; set; }
        public int? VerifiedByUserId { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public int? ApprovedByUserId { get; set; }
        public bool IsAutomatedVerification { get; set; }
        [MaxLength(160)]
        public string PayerName { get; set; } = string.Empty;
        [MaxLength(40)]
        public string PayerPhone { get; set; } = string.Empty;
        [MaxLength(4000)]
        public string ReviewNotes { get; set; } = string.Empty;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        public ICollection<PaymentProof> Proofs { get; set; } = new List<PaymentProof>();
    }
}
