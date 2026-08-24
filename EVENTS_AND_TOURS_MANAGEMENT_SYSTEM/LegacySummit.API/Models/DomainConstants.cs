namespace LegacySummit.API.Models
{
    public static class SystemRoles
    {
        public const string SystemAdmin = "SystemAdmin";
        public const string EventsTeam = "EventsTeam";
        public const string Finance = "Finance";
        public const string InternalAuditor = "InternalAuditor";
        public const string GeneralManager = "GeneralManager";
        public const string ManagingDirector = "ManagingDirector";
        public const string CheckInStaff = "CheckInStaff";
        public const string Client = "Client";

        public static readonly string[] StaffRoles =
        {
            SystemAdmin, EventsTeam, Finance, InternalAuditor,
            GeneralManager, ManagingDirector, CheckInStaff
        };

        public static bool IsKnown(string? role) =>
            !string.IsNullOrWhiteSpace(role) &&
            StaffRoles.Append(Client).Contains(role, StringComparer.OrdinalIgnoreCase);
    }

    public static class EventStatuses
    {
        public const string Draft = "draft";
        public const string Published = "published";
        public const string SalesClosed = "sales_closed";
        public const string Completed = "completed";
        public const string Cancelled = "cancelled";
    }

    public static class ApprovalModes
    {
        public const string Manual = "manual";
        public const string Automatic = "automatic";
        public const string Hybrid = "hybrid";
    }

    public static class TicketRequestStatuses
    {
        public const string AwaitingPayment = "awaiting_payment";
        public const string PaymentSubmitted = "payment_submitted";
        public const string Underpaid = "underpaid";
        public const string OverpaidReview = "overpaid_review";
        public const string PendingApproval = "pending_approval";
        public const string Approved = "approved";
        public const string Rejected = "rejected";
        public const string TicketIssued = "ticket_issued";
        public const string CheckedIn = "checked_in";
        public const string Cancelled = "cancelled";
        public const string Expired = "expired";
        public const string Refunded = "refunded";
    }

    public static class PaymentStatuses
    {
        public const string Pending = "pending";
        public const string Submitted = "submitted";
        public const string Underpaid = "underpaid";
        public const string OverpaidReview = "overpaid_review";
        public const string ProviderVerified = "provider_verified";
        public const string Approved = "approved";
        public const string Rejected = "rejected";
        public const string Failed = "failed";
        public const string Refunded = "refunded";
        public const string Chargeback = "chargeback";
    }

    public static class TicketStatuses
    {
        public const string Issued = "issued";
        public const string CheckedIn = "checked_in";
        public const string Void = "void";
    }

    public static class EventAttendanceStatuses
    {
        public const string Approved = "approved";
        public const string Attended = "attended";
        public const string Cancelled = "cancelled";
    }

    public static class EventAttendanceSources
    {
        public const string ApprovedTicket = "approved_ticket";
        public const string LegacyImport = "legacy_import";
    }

    public static class AllocationTypes
    {
        public const string Paid = "paid";
        public const string Complimentary = "complimentary";
        public const string Sponsor = "sponsor";
        public const string Partner = "partner";
    }

    public static class PaymentMethodTypes
    {
        public const string Card = "card";
        public const string PayPal = "paypal";
        public const string MPesa = "mpesa";
        public const string MPesaMerchant = "mpesa_merchant";
        public const string EcoCash = "ecocash";
        public const string EcoCashMerchant = "ecocash_merchant";
        public const string BankTransfer = "bank_transfer";
        public const string Cash = "cash";
        public const string Other = "other";
    }
}
