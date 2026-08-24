using LegacySummit.API.Data;
using LegacySummit.API.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace LegacySummit.API.Services
{
    public interface ITicketingService
    {
        Task<Ticket> IssueTicketAsync(TicketRequest request, int approvedByUserId);
    }

    public class TicketingService : ITicketingService
    {
        private readonly AppDbContext _context;

        public TicketingService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<Ticket> IssueTicketAsync(TicketRequest request, int approvedByUserId)
        {
            var existing = await _context.Tickets.FirstOrDefaultAsync(t => t.TicketRequestId == request.TicketRequestId);
            if (existing != null) return existing;

            await using var transaction = await _context.Database.BeginTransactionAsync();

            // Get the User from the request
            var user = await _context.Users.FindAsync(request.UserId);
            if (user == null)
                throw new InvalidOperationException("User not found for ticket issuance.");

            // Create or update Attendee record based on User and ticket type
            var attendee = await _context.Attendees
                .Include(a => a.User)
                .FirstOrDefaultAsync(a => a.UserId == user.UserId);

            if (attendee == null)
            {
                // Create new Attendee record when first ticket is purchased
                attendee = new Attendee
                {
                    UserId = user.UserId,
                    FirstName = user.FullName.Split(' ').FirstOrDefault() ?? string.Empty,
                    LastName = string.Join(" ", user.FullName.Split(' ').Skip(1)),
                    Email = user.Email,
                    Phone = user.Phone,
                    AttendeeTypeId = request.EventTicketTypeId, // Assign based on ticket type
                    RegistrationNumber = $"ATT-{DateTime.UtcNow:yyyy}-{CreateCode(12)}",
                    Status = "confirmed",
                    RegistrationDate = DateTime.UtcNow
                };
                _context.Attendees.Add(attendee);
                await _context.SaveChangesAsync();

                // Update the request to use the newly created attendee
                request.AttendeeId = attendee.AttendeeId;
            }
            else
            {
                // Update existing attendee type based on new ticket purchase
                attendee.AttendeeTypeId = request.EventTicketTypeId;
                attendee.Status = "confirmed";
                await _context.SaveChangesAsync();
            }

            var eventYear = request.Event.StartDate.Year;
            string ticketNumber;
            do
            {
                ticketNumber = $"SET-{eventYear}-{CreateCode(10)}";
            } while (await _context.Tickets.AnyAsync(t => t.TicketNumber == ticketNumber));

            var now = DateTime.UtcNow;
            var ticket = new Ticket
            {
                TicketRequestId = request.TicketRequestId,
                TicketNumber = ticketNumber,
                Status = TicketStatuses.Issued,
                IssuedAt = now
            };

            request.Status = TicketRequestStatuses.TicketIssued;
            request.ApprovedAt = now;
            request.ApprovedByUserId = approvedByUserId;
            request.UpdatedAt = now;

            _context.Tickets.Add(ticket);
            if (request.DiscountCodeId.HasValue)
            {
                await _context.DiscountCodes
                    .Where(d => d.DiscountCodeId == request.DiscountCodeId.Value)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(d => d.TimesUsed, d => d.TimesUsed + 1));
            }
            await _context.SaveChangesAsync();

            var attendance = await _context.EventAttendances
                .FirstOrDefaultAsync(a => a.EventId == request.EventId && a.AttendeeId == attendee.AttendeeId);
            if (attendance == null)
            {
                _context.EventAttendances.Add(new EventAttendance
                {
                    EventId = request.EventId,
                    AttendeeId = attendee.AttendeeId,
                    EventTicketTypeId = request.EventTicketTypeId,
                    TicketId = ticket.TicketId,
                    TicketTypeNameSnapshot = request.EventTicketType.Name,
                    Status = EventAttendanceStatuses.Approved,
                    Source = EventAttendanceSources.ApprovedTicket,
                    RegisteredAt = request.RequestedAt,
                    ApprovedAt = now
                });
            }
            else
            {
                attendance.EventTicketTypeId = request.EventTicketTypeId;
                attendance.TicketId = ticket.TicketId;
                attendance.TicketTypeNameSnapshot = request.EventTicketType.Name;
                attendance.Status = EventAttendanceStatuses.Approved;
                attendance.ApprovedAt = now;
            }
            await _context.SaveChangesAsync();

            _context.NotificationLogs.AddRange(
                new NotificationLog
                {
                    TicketId = ticket.TicketId,
                    TicketRequestId = request.TicketRequestId,
                    Channel = "email",
                    Recipient = attendee.Email ?? string.Empty,
                    TemplateName = "approved_ticket",
                    Status = "pending_configuration"
                },
                new NotificationLog
                {
                    TicketId = ticket.TicketId,
                    TicketRequestId = request.TicketRequestId,
                    Channel = "whatsapp",
                    Recipient = attendee.Phone ?? string.Empty,
                    TemplateName = "approved_ticket",
                    Status = "pending_configuration"
                });

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return ticket;
        }

        private static string CreateCode(int length)
        {
            const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            Span<byte> bytes = stackalloc byte[length];
            RandomNumberGenerator.Fill(bytes);
            return new string(bytes.ToArray().Select(b => alphabet[b % alphabet.Length]).ToArray());
        }
    }
}
