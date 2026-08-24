using LegacySummit.API.Models;
using Microsoft.EntityFrameworkCore;

namespace LegacySummit.API.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<ExternalScan> ExternalScans => Set<ExternalScan>();
        public DbSet<Event> Events => Set<Event>();
        public DbSet<EventTicketType> EventTicketTypes => Set<EventTicketType>();
        public DbSet<EventPaymentMethod> EventPaymentMethods => Set<EventPaymentMethod>();
        public DbSet<EventApprover> EventApprovers => Set<EventApprover>();
        public DbSet<EventAttendance> EventAttendances => Set<EventAttendance>();
        public DbSet<AttendeeType> AttendeeTypes => Set<AttendeeType>();
        public DbSet<Attendee> Attendees => Set<Attendee>();
        public DbSet<TicketRequest> TicketRequests => Set<TicketRequest>();
        public DbSet<Payment> Payments => Set<Payment>();
        public DbSet<PaymentProof> PaymentProofs => Set<PaymentProof>();
        public DbSet<ApprovalRecord> ApprovalRecords => Set<ApprovalRecord>();
        public DbSet<Ticket> Tickets => Set<Ticket>();
        public DbSet<CheckinLog> CheckinLogs => Set<CheckinLog>();
        public DbSet<User> Users => Set<User>();
        public DbSet<Evaluation> Evaluations => Set<Evaluation>();
        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
        public DbSet<NotificationLog> NotificationLogs => Set<NotificationLog>();
        public DbSet<FundingContribution> FundingContributions => Set<FundingContribution>();
        public DbSet<DiscountCode> DiscountCodes => Set<DiscountCode>();
        public DbSet<CreditTransaction> CreditTransactions => Set<CreditTransaction>();
        public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
        public DbSet<EventWorkItem> EventWorkItems => Set<EventWorkItem>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
            modelBuilder.Entity<User>().HasIndex(u => u.Username).IsUnique();
            modelBuilder.Entity<User>().Property(u => u.IsActive).HasDefaultValue(true);
            modelBuilder.Entity<User>().Property(u => u.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP(6)");

            modelBuilder.Entity<Attendee>().HasIndex(a => a.Email).IsUnique();
            modelBuilder.Entity<Attendee>().HasIndex(a => a.RegistrationNumber).IsUnique();
            modelBuilder.Entity<Attendee>().HasIndex(a => a.UserId).IsUnique();
            modelBuilder.Entity<Attendee>()
                .HasOne(a => a.User)
                .WithOne()
                .HasForeignKey<Attendee>(a => a.UserId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);

            modelBuilder.Entity<Event>()
                .HasMany(e => e.TicketTypes)
                .WithOne(t => t.Event)
                .HasForeignKey(t => t.EventId)
                .OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<Event>().Property(e => e.Status).HasDefaultValue(EventStatuses.Draft);
            modelBuilder.Entity<Event>().Property(e => e.Currency).HasDefaultValue("LSL");
            modelBuilder.Entity<Event>().Property(e => e.ApprovalMode).HasDefaultValue(ApprovalModes.Manual);
            modelBuilder.Entity<Event>().Property(e => e.RequiredApprovals).HasDefaultValue(1);
            modelBuilder.Entity<Event>().Property(e => e.ReservationMinutes).HasDefaultValue(1440);
            modelBuilder.Entity<Event>().Property(e => e.CheckInRadiusMeters).HasDefaultValue(250);
            modelBuilder.Entity<Event>().Property(e => e.SelfieRequired).HasDefaultValue(true);
            modelBuilder.Entity<Event>().Property(e => e.LocationRequired).HasDefaultValue(true);
            modelBuilder.Entity<Event>().Property(e => e.EvaluationEnabled).HasDefaultValue(true);
            modelBuilder.Entity<Event>().Property(e => e.IsLegacyArchive).HasDefaultValue(false);
            modelBuilder.Entity<Event>().Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP(6)");
            modelBuilder.Entity<Event>().Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP(6)");
            modelBuilder.Entity<EventWorkItem>()
                .HasOne(w => w.Event)
                .WithMany(e => e.WorkItems)
                .HasForeignKey(w => w.EventId)
                .OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<EventWorkItem>()
                .HasOne(w => w.OwnerUser)
                .WithMany()
                .HasForeignKey(w => w.OwnerUserId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<EventWorkItem>()
                .HasIndex(w => new { w.EventId, w.Phase, w.Status });
            modelBuilder.Entity<EventWorkItem>().Property(w => w.Status).HasDefaultValue(EventWorkStatuses.NotStarted);
            modelBuilder.Entity<EventWorkItem>().Property(w => w.Priority).HasDefaultValue(EventWorkPriorities.Normal);
            modelBuilder.Entity<EventWorkItem>().Property(w => w.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP(6)");
            modelBuilder.Entity<EventWorkItem>().Property(w => w.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP(6)");
            modelBuilder.Entity<EventTicketType>()
                .HasIndex(t => new { t.EventId, t.Name })
                .IsUnique();

            modelBuilder.Entity<Event>()
                .HasMany(e => e.PaymentMethods)
                .WithOne(m => m.Event)
                .HasForeignKey(m => m.EventId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Event>()
                .HasMany(e => e.Approvers)
                .WithOne(a => a.Event)
                .HasForeignKey(a => a.EventId)
                .OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<EventApprover>()
                .HasOne(a => a.User)
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TicketRequest>().HasIndex(r => r.RequestNumber).IsUnique();
            modelBuilder.Entity<TicketRequest>().HasIndex(r => r.PaymentReference).IsUnique();
            modelBuilder.Entity<TicketRequest>()
                .HasOne(r => r.Event)
                .WithMany()
                .HasForeignKey(r => r.EventId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<TicketRequest>()
                .HasOne(r => r.User)
                .WithMany()
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<TicketRequest>()
                .HasOne(r => r.Attendee)
                .WithMany()
                .HasForeignKey(r => r.AttendeeId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);
            modelBuilder.Entity<TicketRequest>()
                .HasOne(r => r.EventTicketType)
                .WithMany()
                .HasForeignKey(r => r.EventTicketTypeId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<TicketRequest>()
                .HasOne(r => r.DiscountCode)
                .WithMany()
                .HasForeignKey(r => r.DiscountCodeId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<TicketRequest>()
                .HasOne(r => r.FundingContribution)
                .WithMany()
                .HasForeignKey(r => r.FundingContributionId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Payment>().HasIndex(p => p.TransactionRef).IsUnique();
            modelBuilder.Entity<Payment>().HasIndex(p => p.ProviderTransactionId);
            modelBuilder.Entity<Payment>().Property(p => p.Currency).HasDefaultValue("LSL");
            modelBuilder.Entity<Payment>().Property(p => p.Status).HasDefaultValue(PaymentStatuses.Pending);
            modelBuilder.Entity<Payment>().Property(p => p.PayerName).HasDefaultValue(string.Empty);
            modelBuilder.Entity<Payment>().Property(p => p.PayerPhone).HasDefaultValue(string.Empty);
            modelBuilder.Entity<Payment>().Property(p => p.ReviewNotes).HasDefaultValue(string.Empty);
            modelBuilder.Entity<Payment>().Property(p => p.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP(6)");
            modelBuilder.Entity<Payment>()
                .HasOne(p => p.Attendee)
                .WithMany()
                .HasForeignKey(p => p.AttendeeId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Payment>()
                .HasOne(p => p.TicketRequest)
                .WithMany(r => r.Payments)
                .HasForeignKey(p => p.TicketRequestId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Payment>()
                .HasOne(p => p.EventPaymentMethod)
                .WithMany()
                .HasForeignKey(p => p.EventPaymentMethodId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<PaymentProof>()
                .HasOne(p => p.Payment)
                .WithMany(p => p.Proofs)
                .HasForeignKey(p => p.PaymentId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ApprovalRecord>()
                .HasOne(a => a.TicketRequest)
                .WithMany(r => r.Approvals)
                .HasForeignKey(a => a.TicketRequestId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<ApprovalRecord>()
                .HasOne(a => a.Payment)
                .WithMany()
                .HasForeignKey(a => a.PaymentId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<ApprovalRecord>()
                .HasOne(a => a.ActorUser)
                .WithMany()
                .HasForeignKey(a => a.ActorUserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Ticket>().HasIndex(t => t.TicketNumber).IsUnique();
            modelBuilder.Entity<Ticket>().HasIndex(t => t.TicketRequestId).IsUnique();
            modelBuilder.Entity<Ticket>()
                .HasOne(t => t.TicketRequest)
                .WithOne(r => r.Ticket)
                .HasForeignKey<Ticket>(t => t.TicketRequestId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<CheckinLog>()
                .HasOne(c => c.Attendee)
                .WithMany()
                .HasForeignKey(c => c.AttendeeId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<EventAttendance>()
                .HasIndex(a => new { a.EventId, a.AttendeeId })
                .IsUnique();
            modelBuilder.Entity<EventAttendance>()
                .HasIndex(a => a.TicketId)
                .IsUnique();
            modelBuilder.Entity<EventAttendance>()
                .HasOne(a => a.Event)
                .WithMany(e => e.Attendances)
                .HasForeignKey(a => a.EventId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<EventAttendance>()
                .HasOne(a => a.Attendee)
                .WithMany(a => a.EventAttendances)
                .HasForeignKey(a => a.AttendeeId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<EventAttendance>()
                .HasOne(a => a.EventTicketType)
                .WithMany()
                .HasForeignKey(a => a.EventTicketTypeId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<EventAttendance>()
                .HasOne(a => a.Ticket)
                .WithMany()
                .HasForeignKey(a => a.TicketId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Evaluation>()
                .HasOne(e => e.Event)
                .WithMany(e => e.Evaluations)
                .HasForeignKey(e => e.EventId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Evaluation>()
                .HasOne(e => e.Attendee)
                .WithMany(a => a.Evaluations)
                .HasForeignKey(e => e.AttendeeId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Evaluation>()
                .HasIndex(e => new { e.EventId, e.AttendeeId });

            modelBuilder.Entity<ExternalScan>()
                .HasOne(e => e.Event)
                .WithMany(e => e.ExternalScans)
                .HasForeignKey(e => e.EventId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SystemSetting>().HasIndex(s => s.Key).IsUnique();
            modelBuilder.Entity<SystemSetting>().Property(s => s.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP(6)");
            modelBuilder.Entity<CheckinLog>().Property(c => c.Method).HasDefaultValue("staff_scan");
            modelBuilder.Entity<CheckinLog>().Property(c => c.IpAddress).HasDefaultValue(string.Empty);
            modelBuilder.Entity<CheckinLog>()
                .HasOne(c => c.Ticket)
                .WithMany()
                .HasForeignKey(c => c.TicketId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<CheckinLog>()
                .HasOne(c => c.Event)
                .WithMany()
                .HasForeignKey(c => c.EventId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<NotificationLog>()
                .HasOne(n => n.Ticket)
                .WithMany()
                .HasForeignKey(n => n.TicketId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<NotificationLog>()
                .HasOne(n => n.TicketRequest)
                .WithMany()
                .HasForeignKey(n => n.TicketRequestId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<FundingContribution>()
                .HasOne(f => f.Event)
                .WithMany()
                .HasForeignKey(f => f.EventId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<DiscountCode>()
                .HasOne(d => d.Event)
                .WithMany()
                .HasForeignKey(d => d.EventId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<DiscountCode>()
                .HasIndex(d => new { d.EventId, d.Code })
                .IsUnique();

            modelBuilder.Entity<CreditTransaction>()
                .HasOne(c => c.Attendee)
                .WithMany()
                .HasForeignKey(c => c.AttendeeId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<CreditTransaction>()
                .HasOne(c => c.Event)
                .WithMany()
                .HasForeignKey(c => c.EventId)
                .OnDelete(DeleteBehavior.Restrict);

            foreach (var property in modelBuilder.Model.GetEntityTypes()
                         .SelectMany(t => t.GetProperties())
                         .Where(p => p.ClrType == typeof(decimal) || p.ClrType == typeof(decimal?)))
            {
                property.SetPrecision(18);
                property.SetScale(2);
            }

            modelBuilder.Entity<Event>().Property(e => e.VenueLatitude).HasPrecision(10, 7);
            modelBuilder.Entity<Event>().Property(e => e.VenueLongitude).HasPrecision(10, 7);
            modelBuilder.Entity<CheckinLog>().Property(c => c.Latitude).HasPrecision(10, 7);
            modelBuilder.Entity<CheckinLog>().Property(c => c.Longitude).HasPrecision(10, 7);
        }
    }
}
