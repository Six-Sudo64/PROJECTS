using System.ComponentModel.DataAnnotations;

namespace LegacySummit.API.Models
{
    public class TicketRequest
    {
        [Key]
        public int TicketRequestId { get; set; }

        [MaxLength(40)]
        public string RequestNumber { get; set; } = string.Empty;
        [MaxLength(40)]
        public string PaymentReference { get; set; } = string.Empty;

        public int EventId { get; set; }
        public Event Event { get; set; } = null!;
        public int UserId { get; set; }
        public User User { get; set; } = null!;
        public int? AttendeeId { get; set; }
        public Attendee? Attendee { get; set; }
        public int EventTicketTypeId { get; set; }
        public EventTicketType EventTicketType { get; set; } = null!;
        public int? DiscountCodeId { get; set; }
        public DiscountCode? DiscountCode { get; set; }
        public int? FundingContributionId { get; set; }
        public FundingContribution? FundingContribution { get; set; }

        [MaxLength(30)]
        public string AllocationType { get; set; } = AllocationTypes.Paid;
        [MaxLength(40)]
        public string Status { get; set; } = TicketRequestStatuses.AwaitingPayment;

        public decimal ListPrice { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal CreditAmount { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal CustomerFeeAmount { get; set; }
        public decimal AmountDue { get; set; }
        [MaxLength(3)]
        public string Currency { get; set; } = "LSL";

        public string AllocationReason { get; set; } = string.Empty;
        public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
        public DateTime ReservationExpiresAt { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public int? ApprovedByUserId { get; set; }
        public string RejectionReason { get; set; } = string.Empty;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<Payment> Payments { get; set; } = new List<Payment>();
        public ICollection<ApprovalRecord> Approvals { get; set; } = new List<ApprovalRecord>();
        public Ticket? Ticket { get; set; }
    }
}
