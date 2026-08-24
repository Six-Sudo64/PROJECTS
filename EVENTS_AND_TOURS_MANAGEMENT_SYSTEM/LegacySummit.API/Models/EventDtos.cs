using System.ComponentModel.DataAnnotations;

namespace LegacySummit.API.Models
{
    public class EventUpsertDto
    {
        [Required]
        public string EventName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        [Required]
        public string Venue { get; set; } = string.Empty;
        public string VenueAddress { get; set; } = string.Empty;
        public decimal? VenueLatitude { get; set; }
        public decimal? VenueLongitude { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public DateTime? SalesOpenAt { get; set; }
        public DateTime? SalesCloseAt { get; set; }
        [Range(1, int.MaxValue)]
        public int Capacity { get; set; }
        public string Status { get; set; } = EventStatuses.Draft;
        public string Currency { get; set; } = "LSL";
        public string ApprovalMode { get; set; } = ApprovalModes.Manual;
        [Range(1, 5)]
        public int RequiredApprovals { get; set; } = 1;
        [Range(5, 43200)]
        public int ReservationMinutes { get; set; } = 1440;
        public bool MobileCheckInEnabled { get; set; }
        public DateTime? MobileCheckInOpenAt { get; set; }
        public DateTime? MobileCheckInCloseAt { get; set; }
        [Range(25, 5000)]
        public int CheckInRadiusMeters { get; set; } = 250;
        public bool SelfieRequired { get; set; } = true;
        public bool LocationRequired { get; set; } = true;
        public bool EvaluationEnabled { get; set; } = true;
        public DateTime? EvaluationOpenAt { get; set; }
        public DateTime? EvaluationCloseAt { get; set; }
        public string ContactEmail { get; set; } = string.Empty;
        public string ContactPhone { get; set; } = string.Empty;
        public List<EventTicketTypeDto> TicketTypes { get; set; } = new();
        public List<EventPaymentMethodDto> PaymentMethods { get; set; } = new();
        public List<EventApproverDto> Approvers { get; set; } = new();
    }

    public class EventTicketTypeDto
    {
        public int? EventTicketTypeId { get; set; }
        [Required]
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Benefits { get; set; } = string.Empty;
        [Range(0, 999999999)]
        public decimal Price { get; set; }
        [Range(0, int.MaxValue)]
        public int Capacity { get; set; }
        public bool IsActive { get; set; } = true;
        public int SortOrder { get; set; }
    }

    public class EventPaymentMethodDto
    {
        public int? EventPaymentMethodId { get; set; }
        [Required]
        public string MethodType { get; set; } = PaymentMethodTypes.BankTransfer;
        [Required]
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

    public class EventApproverDto
    {
        public int? EventApproverId { get; set; }
        public int? UserId { get; set; }
        public string ApproverRole { get; set; } = SystemRoles.Finance;
        [Range(1, 5)]
        public int ApprovalLevel { get; set; } = 1;
        public bool IsPrimary { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
