using System.ComponentModel.DataAnnotations;

namespace LegacySummit.API.Models
{
    public class FundingContribution
    {
        [Key]
        public int FundingContributionId { get; set; }
        public int EventId { get; set; }
        public Event Event { get; set; } = null!;
        public string OrganizationName { get; set; } = string.Empty;
        [MaxLength(20)]
        public string ContributorType { get; set; } = AllocationTypes.Sponsor;
        [MaxLength(20)]
        public string ContributionKind { get; set; } = "cash";
        public string Description { get; set; } = string.Empty;
        public decimal AgreedAmount { get; set; }
        public decimal ReceivedAmount { get; set; }
        [MaxLength(3)]
        public string Currency { get; set; } = "LSL";
        [MaxLength(20)]
        public string Status { get; set; } = "pledged";
        public DateTime? ReceivedAt { get; set; }
        public int CreatedByUserId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
