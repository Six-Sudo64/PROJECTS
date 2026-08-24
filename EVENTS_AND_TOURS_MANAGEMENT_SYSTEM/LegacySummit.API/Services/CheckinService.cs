using LegacySummit.API.Data;
using LegacySummit.API.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace LegacySummit.API.Services
{
    public class CheckinService : ICheckinService
    {
        private readonly AppDbContext _context;
        private readonly ITicketTokenService _tokens;

        public CheckinService(AppDbContext context, ITicketTokenService tokens)
        {
            _context = context;
            _tokens = tokens;
        }

        public async Task<CheckinOutcome> StaffScanAsync(string qrOrTicketNumber, string deviceInfo,
            int staffUserId, string ipAddress)
        {
            var value = qrOrTicketNumber.Trim();
            var ticketNumber = _tokens.TryValidate(value, out var validated) ? validated : value;
            var ticket = await TicketQuery().FirstOrDefaultAsync(t => t.TicketNumber == ticketNumber);
            if (ticket == null) return Failed("Ticket not found or QR code is invalid.");
            return await CompleteCheckIn(ticket, "staff_scan", deviceInfo, ipAddress,
                staffUserId, null, null, null, null, null, null, null);
        }

        public async Task<CheckinOutcome> MobileCheckInAsync(string qrPayload, string method,
            byte[] selfieData, string selfieContentType, decimal latitude, decimal longitude,
            decimal accuracyMeters, string deviceInfo, int clientUserId, string ipAddress)
        {
            if (!_tokens.TryValidate(qrPayload, out var ticketNumber))
                return Failed("Ticket QR code is invalid.");
            if (method != "mobile_self_checkin" && method != "walk_in")
                return Failed("Unknown mobile check-in method.");

            var ticket = await TicketQuery().FirstOrDefaultAsync(t => t.TicketNumber == ticketNumber);
            if (ticket == null) return Failed("Ticket not found.");
            if (ticket.TicketRequest.UserId != clientUserId)
                return Failed("This ticket does not belong to the signed-in attendee.");

            var eventItem = ticket.TicketRequest.Event;
            var now = DateTime.UtcNow;
            if (!eventItem.MobileCheckInEnabled)
                return Failed("Mobile/walk-in check-in is not enabled for this event.");
            if (!eventItem.MobileCheckInOpenAt.HasValue || !eventItem.MobileCheckInCloseAt.HasValue ||
                now < eventItem.MobileCheckInOpenAt || now > eventItem.MobileCheckInCloseAt)
                return Failed("Mobile/walk-in check-in is outside the authorized period.");
            if (eventItem.SelfieRequired && selfieData.Length == 0)
                return Failed("A live selfie is required.");
            if (!eventItem.VenueLatitude.HasValue || !eventItem.VenueLongitude.HasValue)
                return Failed("The venue location has not been configured.");
            if (accuracyMeters <= 0 || accuracyMeters > 500)
                return Failed("Location accuracy is too low. Enable precise location and try again.");

            var distance = DistanceMeters(latitude, longitude,
                eventItem.VenueLatitude.Value, eventItem.VenueLongitude.Value);
            var allowedDistance = eventItem.CheckInRadiusMeters + Math.Min((double)accuracyMeters, 50d);
            if (distance > allowedDistance)
                return Failed($"You are approximately {Math.Round(distance)} metres from the venue and outside the authorized check-in area.");

            var selfieHash = selfieData.Length == 0 ? null : Convert.ToHexString(SHA256.HashData(selfieData));
            return await CompleteCheckIn(ticket, method, deviceInfo, ipAddress, null,
                latitude, longitude, accuracyMeters, true, selfieData, selfieContentType, selfieHash,
                (decimal)Math.Round(distance, 2));
        }

        public async Task<List<CheckinLogDto>> GetCheckinLogsAsync()
        {
            return await _context.CheckinLogs.AsNoTracking()
                .OrderByDescending(c => c.CheckInTime)
                .Select(c => new CheckinLogDto
                {
                    LogId = c.LogId,
                    AttendeeId = c.AttendeeId,
                    TicketId = c.TicketId,
                    EventId = c.EventId,
                    TicketNumber = c.Ticket != null ? c.Ticket.TicketNumber : string.Empty,
                    AttendeeName = (c.Attendee.FirstName ?? "") + " " + (c.Attendee.LastName ?? ""),
                    EventName = c.Event != null ? c.Event.EventName : string.Empty,
                    CheckInTime = c.CheckInTime,
                    Method = c.Method,
                    DeviceInfo = c.DeviceInfo,
                    Latitude = c.Latitude,
                    Longitude = c.Longitude,
                    LocationAccuracyMeters = c.LocationAccuracyMeters,
                    WithinGeofence = c.WithinGeofence,
                    HasSelfie = c.SelfieData != null && c.SelfieData.Length > 0,
                    CheckedInByUserId = c.CheckedInByUserId
                })
                .ToListAsync();
        }

        private IQueryable<Ticket> TicketQuery() => _context.Tickets
            .Include(t => t.TicketRequest).ThenInclude(r => r.Event)
            .Include(t => t.TicketRequest).ThenInclude(r => r.EventTicketType)
            .Include(t => t.TicketRequest).ThenInclude(r => r.User);

        private async Task<CheckinOutcome> CompleteCheckIn(Ticket ticket, string method,
            string deviceInfo, string ipAddress, int? staffUserId, decimal? latitude,
            decimal? longitude, decimal? accuracy, bool? withinGeofence, byte[]? selfie,
            string? selfieContentType, string? selfieHash, decimal? distance = null)
        {
            if (ticket.Status == TicketStatuses.CheckedIn)
                return Duplicate(ticket, distance);
            if (ticket.Status != TicketStatuses.Issued)
                return Failed($"Ticket cannot be checked in because its status is '{ticket.Status}'.");

            await using var transaction = await _context.Database.BeginTransactionAsync();
            var now = DateTime.UtcNow;
            var updated = await _context.Tickets
                .Where(t => t.TicketId == ticket.TicketId && t.Status == TicketStatuses.Issued)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(t => t.Status, TicketStatuses.CheckedIn)
                    .SetProperty(t => t.CheckedInAt, now));
            if (updated == 0)
            {
                await transaction.RollbackAsync();
                var current = await TicketQuery().AsNoTracking().FirstAsync(t => t.TicketId == ticket.TicketId);
                return Duplicate(current, distance);
            }

            ticket.TicketRequest.Status = TicketRequestStatuses.CheckedIn;
            ticket.TicketRequest.UpdatedAt = now;
            
            // Update attendee status and check-in time using the User relationship
            var attendee = await _context.Attendees
                .FirstOrDefaultAsync(a => a.UserId == ticket.TicketRequest.User.UserId);
            if (attendee != null)
            {
                attendee.Status = "checked_in";
                attendee.CheckInTime = now;
            }
            
            var attendeeId = attendee?.AttendeeId ?? 0;
            
            await _context.EventAttendances
                .Where(a => a.EventId == ticket.TicketRequest.EventId &&
                    a.AttendeeId == attendeeId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(a => a.Status, EventAttendanceStatuses.Attended)
                    .SetProperty(a => a.CheckedInAt, now));
            _context.CheckinLogs.Add(new CheckinLog
            {
                AttendeeId = attendeeId,
                TicketId = ticket.TicketId,
                EventId = ticket.TicketRequest.EventId,
                CheckInTime = now,
                Method = method,
                DeviceInfo = deviceInfo,
                CheckedInByUserId = staffUserId,
                IpAddress = ipAddress,
                Latitude = latitude,
                Longitude = longitude,
                LocationAccuracyMeters = accuracy,
                WithinGeofence = withinGeofence,
                SelfieData = selfie,
                SelfieContentType = selfieContentType,
                SelfieSha256 = selfieHash
            });
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            // Get attendee name from User relationship since Attendee may not exist yet
            var attendeeName = ticket.TicketRequest.User.FullName;
            
            return new CheckinOutcome
            {
                Success = true,
                Message = "Check-in completed successfully.",
                TicketNumber = ticket.TicketNumber,
                AttendeeName = attendeeName,
                EventName = ticket.TicketRequest.Event.EventName,
                TicketType = ticket.TicketRequest.EventTicketType.Name,
                Method = method,
                CheckedInAt = now,
                DistanceFromVenueMeters = distance
            };
        }

        private static CheckinOutcome Duplicate(Ticket ticket, decimal? distance) => new()
        {
            Success = false,
            IsDuplicate = true,
            Message = $"This ticket was already checked in at {ticket.CheckedInAt:yyyy-MM-dd HH:mm:ss} UTC.",
            TicketNumber = ticket.TicketNumber,
            AttendeeName = ticket.TicketRequest.User.FullName,
            EventName = ticket.TicketRequest.Event.EventName,
            TicketType = ticket.TicketRequest.EventTicketType.Name,
            CheckedInAt = ticket.CheckedInAt,
            DistanceFromVenueMeters = distance
        };

        private static CheckinOutcome Failed(string message) => new() { Success = false, Message = message };

        private static double DistanceMeters(decimal lat1, decimal lon1, decimal lat2, decimal lon2)
        {
            const double earthRadius = 6371000d;
            static double ToRadians(decimal degrees) => (double)degrees * Math.PI / 180d;
            var phi1 = ToRadians(lat1);
            var phi2 = ToRadians(lat2);
            var dPhi = ToRadians(lat2 - lat1);
            var dLambda = ToRadians(lon2 - lon1);
            var a = Math.Sin(dPhi / 2) * Math.Sin(dPhi / 2) +
                    Math.Cos(phi1) * Math.Cos(phi2) *
                    Math.Sin(dLambda / 2) * Math.Sin(dLambda / 2);
            return earthRadius * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        }
    }
}
