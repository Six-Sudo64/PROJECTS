using System.ComponentModel.DataAnnotations;

namespace LegacySummit.API.Models
{
    public class Event
    {
        [Key]
        public int EventId { get; set; }

        [MaxLength(180)]
        public string EventName { get; set; } = string.Empty;
        [MaxLength(4000)]
        public string Description { get; set; } = string.Empty;

        [MaxLength(180)]
        public string Venue { get; set; } = string.Empty;
        [MaxLength(500)]
        public string VenueAddress { get; set; } = string.Empty;
        public decimal? VenueLatitude { get; set; }
        public decimal? VenueLongitude { get; set; }

        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public DateTime? SalesOpenAt { get; set; }
        public DateTime? SalesCloseAt { get; set; }
        public int Capacity { get; set; }

        [MaxLength(20)]
        public string Status { get; set; } = EventStatuses.Draft;

        [MaxLength(3)]
        public string Currency { get; set; } = "LSL";

        [MaxLength(20)]
        public string ApprovalMode { get; set; } = ApprovalModes.Manual;
        public int RequiredApprovals { get; set; } = 1;
        public int ReservationMinutes { get; set; } = 1440;

        public bool MobileCheckInEnabled { get; set; }
        public DateTime? MobileCheckInOpenAt { get; set; }
        public DateTime? MobileCheckInCloseAt { get; set; }
        public int CheckInRadiusMeters { get; set; } = 250;
        public bool SelfieRequired { get; set; } = true;
        public bool LocationRequired { get; set; } = true;

        public bool EvaluationEnabled { get; set; } = true;
        public DateTime? EvaluationOpenAt { get; set; }
        public DateTime? EvaluationCloseAt { get; set; }
        public bool IsLegacyArchive { get; set; }

        [MaxLength(180)]
        public string ContactEmail { get; set; } = string.Empty;
        [MaxLength(40)]
        public string ContactPhone { get; set; } = string.Empty;
        public int? CreatedByUserId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<EventTicketType> TicketTypes { get; set; } = new List<EventTicketType>();
        public ICollection<EventPaymentMethod> PaymentMethods { get; set; } = new List<EventPaymentMethod>();
        public ICollection<EventApprover> Approvers { get; set; } = new List<EventApprover>();
        public ICollection<EventAttendance> Attendances { get; set; } = new List<EventAttendance>();
        public ICollection<Evaluation> Evaluations { get; set; } = new List<Evaluation>();
        public ICollection<ExternalScan> ExternalScans { get; set; } = new List<ExternalScan>();
        public ICollection<EventWorkItem> WorkItems { get; set; } = new List<EventWorkItem>();
    }
}
