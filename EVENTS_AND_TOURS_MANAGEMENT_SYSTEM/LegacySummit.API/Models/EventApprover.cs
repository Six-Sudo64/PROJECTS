using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace LegacySummit.API.Models
{
    public class EventApprover
    {
        [Key]
        public int EventApproverId { get; set; }
        public int EventId { get; set; }
        [JsonIgnore]
        public Event Event { get; set; } = null!;
        public int? UserId { get; set; }
        public User? User { get; set; }
        [MaxLength(40)]
        public string ApproverRole { get; set; } = SystemRoles.Finance;
        public int ApprovalLevel { get; set; } = 1;
        public bool IsPrimary { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
