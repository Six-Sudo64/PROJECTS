using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace LegacySummit.API.Models
{
    public class PaymentProof
    {
        [Key]
        public int PaymentProofId { get; set; }
        public int PaymentId { get; set; }
        [JsonIgnore]
        public Payment Payment { get; set; } = null!;
        public string FileName { get; set; } = string.Empty;
        [MaxLength(100)]
        public string ContentType { get; set; } = string.Empty;
        public byte[] FileData { get; set; } = Array.Empty<byte>();
        [MaxLength(64)]
        public string Sha256 { get; set; } = string.Empty;
        public bool IsProviderGenerated { get; set; }
        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
        public int? UploadedByUserId { get; set; }
    }
}
