using System.ComponentModel.DataAnnotations;

namespace LegacySummit.API.Models
{
    public class SystemSetting
    {
        [Key]
        public int SystemSettingId { get; set; }
        [MaxLength(120)]
        public string Key { get; set; } = string.Empty;
        public string ValueJson { get; set; } = "{}";
        [MaxLength(300)]
        public string Description { get; set; } = string.Empty;
        public int? UpdatedByUserId { get; set; }
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
