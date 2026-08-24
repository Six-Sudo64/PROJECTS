using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace LegacySummit.API.Models
{
    public class EventPaymentMethod
    {
        [Key]
        public int EventPaymentMethodId { get; set; }
        public int EventId { get; set; }
        [JsonIgnore]
        public Event Event { get; set; } = null!;

        [MaxLength(40)]
        public string MethodType { get; set; } = PaymentMethodTypes.BankTransfer;
        [MaxLength(100)]
        public string DisplayName { get; set; } = string.Empty;
        public string Instructions { get; set; } = string.Empty;
        public string AccountName { get; set; } = string.Empty;
        public string AccountIdentifier { get; set; } = string.Empty;
        public string BankName { get; set; } = string.Empty;
        public string BranchCode { get; set; } = string.Empty;
        public string MerchantCode { get; set; } = string.Empty;
        public bool IsAutomated { get; set; }
        public bool IsConfigured { get; set; }
        public bool IsActive { get; set; } = true;
        public int SortOrder { get; set; }
    }
}
