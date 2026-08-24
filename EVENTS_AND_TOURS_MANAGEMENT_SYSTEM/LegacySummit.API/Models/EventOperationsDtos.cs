using System.ComponentModel.DataAnnotations;

namespace LegacySummit.API.Models
{
    public class EventWorkItemDto
    {
        [Required, MaxLength(180)]
        public string Title { get; set; } = string.Empty;
        [MaxLength(2000)]
        public string Description { get; set; } = string.Empty;
        [Required, MaxLength(24)]
        public string Phase { get; set; } = EventWorkPhases.BeforeEvent;
        [Required, MaxLength(60)]
        public string Workstream { get; set; } = "General";
        [Required, MaxLength(24)]
        public string Status { get; set; } = EventWorkStatuses.NotStarted;
        [Required, MaxLength(16)]
        public string Priority { get; set; } = EventWorkPriorities.Normal;
        [Required, MaxLength(40)]
        public string OwnerRole { get; set; } = SystemRoles.EventsTeam;
        public int? OwnerUserId { get; set; }
        public DateTime? DueAt { get; set; }
        public bool IsCritical { get; set; }
        [MaxLength(500)]
        public string EvidenceReference { get; set; } = string.Empty;
        [MaxLength(4000)]
        public string Notes { get; set; } = string.Empty;
    }
}
