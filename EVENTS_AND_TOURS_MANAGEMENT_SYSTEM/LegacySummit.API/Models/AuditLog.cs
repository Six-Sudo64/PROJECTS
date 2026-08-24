using System.ComponentModel.DataAnnotations;

namespace LegacySummit.API.Models
{
    public class AuditLog
    {
        [Key]
        public long AuditLogId { get; set; }
        public int? ActorUserId { get; set; }
        [MaxLength(160)]
        public string ActorName { get; set; } = "system";
        [MaxLength(40)]
        public string ActorRole { get; set; } = "system";
        [MaxLength(100)]
        public string Action { get; set; } = string.Empty;
        [MaxLength(80)]
        public string EntityType { get; set; } = string.Empty;
        [MaxLength(80)]
        public string EntityId { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        public string MetadataJson { get; set; } = "{}";
        public string IpAddress { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
