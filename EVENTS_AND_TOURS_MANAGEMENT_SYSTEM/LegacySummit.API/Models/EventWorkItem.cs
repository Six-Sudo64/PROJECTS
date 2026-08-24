using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace LegacySummit.API.Models
{
    public static class EventWorkPhases
    {
        public const string BeforeEvent = "before_event";
        public const string EventDay = "event_day";
        public const string AfterEvent = "after_event";
        public static readonly string[] All = { BeforeEvent, EventDay, AfterEvent };
    }

    public static class EventWorkStatuses
    {
        public const string NotStarted = "not_started";
        public const string InProgress = "in_progress";
        public const string Blocked = "blocked";
        public const string Complete = "complete";
        public const string Cancelled = "cancelled";
        public static readonly string[] All = { NotStarted, InProgress, Blocked, Complete, Cancelled };
    }

    public static class EventWorkPriorities
    {
        public const string Low = "low";
        public const string Normal = "normal";
        public const string High = "high";
        public const string Critical = "critical";
        public static readonly string[] All = { Low, Normal, High, Critical };
    }

    public class EventWorkItem
    {
        [Key]
        public int EventWorkItemId { get; set; }
        public int EventId { get; set; }
        [JsonIgnore]
        public Event Event { get; set; } = null!;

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
        public User? OwnerUser { get; set; }
        public DateTime? DueAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public bool IsCritical { get; set; }
        [MaxLength(500)]
        public string EvidenceReference { get; set; } = string.Empty;
        [MaxLength(4000)]
        public string Notes { get; set; } = string.Empty;
        public int CreatedByUserId { get; set; }
        public int UpdatedByUserId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
