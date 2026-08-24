using LegacySummit.API.Data;
using LegacySummit.API.Models;
using Microsoft.EntityFrameworkCore;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace LegacySummit.API.Services
{
    public interface ISupportAssistantService
    {
        Task<SupportAnswerDto> AskAsync(string role, string question, CancellationToken cancellationToken);
    }

    public class SupportAssistantService : ISupportAssistantService
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly IHttpClientFactory _httpClientFactory;

        public SupportAssistantService(AppDbContext context, IConfiguration configuration,
            IHttpClientFactory httpClientFactory)
        {
            _context = context;
            _configuration = configuration;
            _httpClientFactory = httpClientFactory;
        }

        public async Task<SupportAnswerDto> AskAsync(string role, string question,
            CancellationToken cancellationToken)
        {
            var profile = await LoadProfile(cancellationToken);
            var events = await _context.Events.AsNoTracking()
                .Where(e => role != SystemRoles.Client || e.Status == EventStatuses.Published)
                .OrderBy(e => e.StartDate)
                .Take(10)
                .Select(e => new
                {
                    e.EventName, e.Description, e.Venue, e.VenueAddress, e.StartDate, e.EndDate,
                    e.Status, e.ContactEmail, e.ContactPhone, e.VenueLatitude, e.VenueLongitude
                })
                .ToListAsync(cancellationToken);

            var apiKey = _configuration["OpenAI:ApiKey"];
            if (!string.IsNullOrWhiteSpace(apiKey))
            {
                try
                {
                    var context = JsonSerializer.Serialize(new { role, events, support = profile });
                    var requestBody = JsonSerializer.Serialize(new
                    {
                        model = _configuration["OpenAI:Model"] ?? "gpt-5.6",
                        instructions = "You are the Scenery Events and Tours support assistant. Answer only from the supplied role-safe context. Never reveal secrets, personal attendee data, payment proof, selfie evidence, or internal records. Give concise operational steps. Event, ticket, payment, venue and travel questions escalate only to EventEnquiries contacts. Login, access, software failure and system configuration questions escalate only to SystemSupport contacts.",
                        input = $"ROLE-SAFE CONTEXT:\n{context}\n\nQUESTION:\n{question}",
                        max_output_tokens = 500
                    });
                    var client = _httpClientFactory.CreateClient();
                    using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/responses");
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
                    request.Content = new StringContent(requestBody, Encoding.UTF8, "application/json");
                    using var response = await client.SendAsync(request, cancellationToken);
                    if (response.IsSuccessStatusCode)
                    {
                        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
                        var answer = ExtractText(document.RootElement);
                        if (!string.IsNullOrWhiteSpace(answer)) return Build(profile, answer, "ai", IsSystemQuestion(question));
                    }
                }
                catch (Exception) when (!cancellationToken.IsCancellationRequested) { }
            }
            return Build(profile, GuidedAnswer(role, question, events.Select(e =>
                $"{e.EventName} at {e.Venue} on {e.StartDate:dd MMM yyyy}").ToList(), profile),
                "guided", IsSystemQuestion(question));
        }

        private async Task<PublicSystemProfileDto> LoadProfile(CancellationToken cancellationToken)
        {
            var json = await _context.SystemSettings.AsNoTracking()
                .Where(s => s.Key == "public.profile")
                .Select(s => s.ValueJson)
                .FirstOrDefaultAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(json))
            {
                try
                {
                    var profile = JsonSerializer.Deserialize<PublicSystemProfileDto>(json,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    if (profile != null) return profile;
                }
                catch (JsonException) { }
            }
            return new PublicSystemProfileDto();
        }

        private static SupportAnswerDto Build(PublicSystemProfileDto profile, string answer, string mode,
            bool systemQuestion) => new()
        {
            Answer = answer,
            Mode = mode,
            EscalationLabel = systemQuestion ? "System support" : "Event enquiries",
            EscalationPhone = systemQuestion ? profile.SystemSupportPhone : profile.EventEnquiriesPhone,
            EscalationEmail = systemQuestion ? profile.SystemSupportEmail : profile.EventEnquiriesEmail,
            SystemSupportPhone = profile.SystemSupportPhone,
            SystemSupportEmail = profile.SystemSupportEmail,
            EventEnquiriesPhone = profile.EventEnquiriesPhone,
            EventEnquiriesEmail = profile.EventEnquiriesEmail
        };

        private static bool IsSystemQuestion(string question)
        {
            var value = question.ToLowerInvariant();
            return value.Contains("login") || value.Contains("sign in") || value.Contains("password") ||
                value.Contains("account locked") || value.Contains("failed to fetch") ||
                value.Contains("system") || value.Contains("software") || value.Contains("technical") ||
                value.Contains("bug") || value.Contains("role") || value.Contains("access") ||
                value.Contains("permission") || value.Contains("configuration");
        }

        private static string GuidedAnswer(string role, string question, List<string> events,
            PublicSystemProfileDto profile)
        {
            var value = question.ToLowerInvariant();
            if (value.Contains("pay") || value.Contains("mpesa") || value.Contains("ecocash") || value.Contains("bank"))
                return "Open My tickets, select Pay, choose an available event payment method, use the exact payment reference, and upload the required proof. Finance or the event's assigned approver verifies the amount and evidence before a ticket is issued.";
            if (value.Contains("ticket") || value.Contains("qr"))
                return "A QR ticket appears only after the request and payment are approved. Open My tickets to display or print it. The code accepts one successful check-in; a second scan reports the original check-in time.";
            if (value.Contains("check") || value.Contains("selfie"))
                return "Staff may scan the approved QR at admission. Mobile/walk-in check-in appears only during the event team's authorized window and requires the ticket owner's live selfie, precise location, and venue geofence validation.";
            if (value.Contains("direction") || value.Contains("gps") || value.Contains("venue") || value.Contains("location"))
                return events.Count > 0 ? $"Use the Directions action on the event or ticket. Current event information: {string.Join("; ", events)}." : "No published venue is available yet. Please contact the events team.";
            if (value.Contains("evaluat") || value.Contains("feedback"))
                return "After a verified attendance, open Evaluations in the client portal. Each event controls its own feedback period, and only one evaluation can be submitted per attendee per event.";
            if (value.Contains("role") || value.Contains("access") || value.Contains("permission"))
                return $"You are signed in as {role}. The portal shows only the modules assigned to that role. Access changes are made by the System Administrator and recorded in the audit log.";
            if (value.Contains("contact") || value.Contains("human") || value.Contains("help"))
                return IsSystemQuestion(question)
                    ? $"For technical system support, call {profile.SystemSupportPhone} or email {profile.SystemSupportEmail}."
                    : $"For event, ticket, payment, venue or travel enquiries, call {profile.EventEnquiriesPhone} or email {profile.EventEnquiriesEmail}.";
            return events.Count > 0
                ? $"I can help with events, payments, approvals, QR tickets, directions, check-in, evaluations, or role access. Current event information: {string.Join("; ", events)}."
                : $"I can help with events, payments, approvals, QR tickets, directions, check-in, evaluations, or role access. For event enquiries, email {profile.EventEnquiriesEmail}.";
        }

        private static string ExtractText(JsonElement root)
        {
            if (root.TryGetProperty("output_text", out var direct) && direct.ValueKind == JsonValueKind.String)
                return direct.GetString() ?? string.Empty;
            if (!root.TryGetProperty("output", out var output) || output.ValueKind != JsonValueKind.Array)
                return string.Empty;
            foreach (var item in output.EnumerateArray())
            {
                if (!item.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.Array) continue;
                foreach (var part in content.EnumerateArray())
                    if (part.TryGetProperty("text", out var text) && text.ValueKind == JsonValueKind.String)
                        return text.GetString() ?? string.Empty;
            }
            return string.Empty;
        }
    }
}
