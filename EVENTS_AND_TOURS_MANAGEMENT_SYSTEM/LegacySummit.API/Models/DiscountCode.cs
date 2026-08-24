using System.ComponentModel.DataAnnotations;

namespace LegacySummit.API.Models
{
    public class DiscountCode
    {
        [Key]
        public int DiscountCodeId { get; set; }
        public int EventId { get; set; }
        public Event Event { get; set; } = null!;
        [MaxLength(40)]
        public string Code { get; set; } = string.Empty;
        [MaxLength(20)]
        public string DiscountType { get; set; } = "fixed";
        public decimal Value { get; set; }
        public int? UsageLimit { get; set; }
        public int TimesUsed { get; set; }
        public DateTime? StartsAt { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public bool IsActive { get; set; } = true;
        public string Reason { get; set; } = string.Empty;
        public int CreatedByUserId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
