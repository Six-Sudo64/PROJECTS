using System.ComponentModel.DataAnnotations;

namespace LegacySummit.API.Models
{
    public class PaymentSubmissionDto
    {
        [Required]
        public int TicketRequestId { get; set; }
        [Required]
        public int EventPaymentMethodId { get; set; }
        [Range(0.01, 999999999)]
        public decimal Amount { get; set; }
        [Required]
        public string TransactionReference { get; set; } = string.Empty;
        [Required]
        public string PayerName { get; set; } = string.Empty;
        [Required]
        public string PayerPhone { get; set; } = string.Empty;
        public DateTime? PaidAt { get; set; }
        public IFormFile? Proof { get; set; }
    }

    public class MobileCheckinSubmissionDto
    {
        [Required]
        public string QrPayload { get; set; } = string.Empty;
        [Required]
        public string Method { get; set; } = string.Empty;
        public decimal Latitude { get; set; }
        public decimal Longitude { get; set; }
        [Range(0.01, 500)]
        public decimal AccuracyMeters { get; set; }
        public string DeviceInfo { get; set; } = string.Empty;
        public IFormFile? Selfie { get; set; }
    }

    public class CreateTicketRequestDto
    {
        [Required]
        public int EventId { get; set; }
        [Required]
        public int EventTicketTypeId { get; set; }
        public string? DiscountCode { get; set; }
    }

    public class AllocateTicketDto
    {
        [Required]
        public int EventId { get; set; }
        [Required]
        public int EventTicketTypeId { get; set; }
        [Required]
        public int AttendeeId { get; set; }
        [Required]
        public string AllocationType { get; set; } = AllocationTypes.Complimentary;
        [Required]
        public string Reason { get; set; } = string.Empty;
        public int? FundingContributionId { get; set; }
    }

    public class PaymentReviewDto
    {
        public string Notes { get; set; } = string.Empty;
    }

    public class RejectPaymentDto
    {
        [Required]
        public string Reason { get; set; } = string.Empty;
    }

    public class PaymentAdjustmentDto
    {
        [Required]
        public string Type { get; set; } = "refund";
        [Range(0.01, 999999999)]
        public decimal Amount { get; set; }
        [Required]
        public string Reason { get; set; } = string.Empty;
    }

    public class FundingContributionDto
    {
        [Required]
        public int EventId { get; set; }
        [Required]
        public string OrganizationName { get; set; } = string.Empty;
        [Required]
        public string ContributorType { get; set; } = AllocationTypes.Sponsor;
        [Required]
        public string ContributionKind { get; set; } = "cash";
        public string Description { get; set; } = string.Empty;
        public decimal AgreedAmount { get; set; }
        public decimal ReceivedAmount { get; set; }
        public string Currency { get; set; } = "LSL";
        public string Status { get; set; } = "pledged";
        public DateTime? ReceivedAt { get; set; }
    }

    public class DiscountCodeDto
    {
        [Required]
        public int EventId { get; set; }
        [Required]
        public string Code { get; set; } = string.Empty;
        public string DiscountType { get; set; } = "fixed";
        public decimal Value { get; set; }
        public int? UsageLimit { get; set; }
        public DateTime? StartsAt { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public bool IsActive { get; set; } = true;
        public string Reason { get; set; } = string.Empty;
    }

    public class CreditTransactionDto
    {
        [Required]
        public int AttendeeId { get; set; }
        public int? EventId { get; set; }
        [Required]
        public string EntryType { get; set; } = "issued";
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "LSL";
        [Required]
        public string Reason { get; set; } = string.Empty;
        public DateTime? ExpiresAt { get; set; }
    }
}
