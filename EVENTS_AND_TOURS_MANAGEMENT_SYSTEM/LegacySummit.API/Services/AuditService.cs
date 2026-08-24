using LegacySummit.API.Data;
using LegacySummit.API.Models;
using System.Security.Claims;
using System.Text.Json;

namespace LegacySummit.API.Services
{
    public interface IAuditService
    {
        Task WriteAsync(ClaimsPrincipal? actor, HttpContext? httpContext, string action,
            string entityType, string entityId, string summary, object? metadata = null);
    }

    public class AuditService : IAuditService
    {
        private readonly AppDbContext _context;

        public AuditService(AppDbContext context)
        {
            _context = context;
        }

        public async Task WriteAsync(ClaimsPrincipal? actor, HttpContext? httpContext, string action,
            string entityType, string entityId, string summary, object? metadata = null)
        {
            int? actorId = null;
            if (int.TryParse(actor?.FindFirstValue(ClaimTypes.NameIdentifier), out var parsed))
                actorId = parsed;

            _context.AuditLogs.Add(new AuditLog
            {
                ActorUserId = actorId,
                ActorName = actor?.Identity?.Name ?? "system",
                ActorRole = actor?.FindFirstValue(ClaimTypes.Role) ?? "system",
                Action = action,
                EntityType = entityType,
                EntityId = entityId,
                Summary = summary,
                MetadataJson = metadata == null ? "{}" : JsonSerializer.Serialize(metadata),
                IpAddress = httpContext?.Connection.RemoteIpAddress?.ToString() ?? string.Empty,
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
        }
    }
}
