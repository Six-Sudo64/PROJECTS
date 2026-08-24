using LegacySummit.API.Data;
using LegacySummit.API.Models;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace LegacySummit.API.Services
{
    public interface ISupportAssistantService
    {
        Task<SupportAnswerDto> AskAsync(string role, string question, CancellationToken cancellationToken);
    }

    public class SupportAssistantService : ISupportAssistantService
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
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

        public async Task<SupportAnswerDto> AskAsync(string role, string question, CancellationToken cancellationToken)
        {
            var profile = await LoadProfile(cancellationToken);
            var events = await LoadEvents(role, cancellationToken);
            var research = await GatherResearch(question, events, cancellationToken);
            var systemQuestion = IsSystemQuestion(question);

            var apiKey = _configuration["OpenAI:ApiKey"];
            if (!string.IsNullOrWhiteSpace(apiKey))
            {
                var ai = await TryOpenAi(apiKey, role, question, profile, events, research, cancellationToken);
                if (!string.IsNullOrWhiteSpace(ai))
                    return Build(profile, ai, "ai", systemQuestion, research.Sources);
            }

            return Build(profile, ComposeAnswer(role, question, events, profile, research),
                research.Sources.Count > 0 ? "live" : "guided", systemQuestion, research.Sources);
        }

        private async Task<List<EventBrief>> LoadEvents(string role, CancellationToken cancellationToken) =>
            await _context.Events.AsNoTracking()
                .Where(e => role != SystemRoles.Client || e.Status == EventStatuses.Published)
                .OrderBy(e => e.StartDate)
                .Take(12)
                .Select(e => new EventBrief
                {
                    EventName = e.EventName, Description = e.Description, Venue = e.Venue,
                    VenueAddress = e.VenueAddress, StartDate = e.StartDate, EndDate = e.EndDate,
                    Status = e.Status, ContactEmail = e.ContactEmail, ContactPhone = e.ContactPhone,
                    VenueLatitude = e.VenueLatitude, VenueLongitude = e.VenueLongitude
                })
                .ToListAsync(cancellationToken);

        private async Task<string?> TryOpenAi(string apiKey, string role, string question,
            PublicSystemProfileDto profile, List<EventBrief> events, ResearchBundle research,
            CancellationToken cancellationToken)
        {
            try
            {
                var context = JsonSerializer.Serialize(new
                {
                    role,
                    events,
                    support = profile,
                    liveResearch = research.Notes,
                    sources = research.Sources,
                    localTime = TimeInMaseru()
                });
                var model = _configuration["OpenAI:Model"];
                if (string.IsNullOrWhiteSpace(model) || model.StartsWith("gpt-5", StringComparison.OrdinalIgnoreCase))
                    model = "gpt-4o-mini";

                var requestBody = JsonSerializer.Serialize(new
                {
                    model,
                    instructions = "You are the Scenery Events and Tours concierge in Lesotho. Answer the guest or staff member helpfully and specifically. Use live research when provided. You may answer weather, clothing, travel, currency, local knowledge, tourism, hospitality, health-and-safety at a practical level, current affairs summaries from supplied research, and event-system how-to. Never invent live numbers that contradict the research. Never reveal secrets, passwords, JWT keys, payment proof, selfies, personal attendee records or other guests' data. For medical, legal or immigration decisions, give practical orientation and tell the person to confirm with the official authority. Keep answers concise and useful.",
                    input = $"CONTEXT:\n{context}\n\nQUESTION:\n{question}",
                    max_output_tokens = 700
                });
                var client = _httpClientFactory.CreateClient("knowledge");
                using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/responses");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
                request.Content = new StringContent(requestBody, Encoding.UTF8, "application/json");
                using var response = await client.SendAsync(request, cancellationToken);
                if (!response.IsSuccessStatusCode) return null;
                using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
                var text = ExtractText(document.RootElement);
                return string.IsNullOrWhiteSpace(text) ? null : text;
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
                return null;
            }
        }

        private async Task<ResearchBundle> GatherResearch(string question, List<EventBrief> events,
            CancellationToken cancellationToken)
        {
            var bundle = new ResearchBundle();
            var q = question.ToLowerInvariant();
            var place = ExtractPlace(question) ?? FirstEventPlace(events) ?? "Maseru";

            var tasks = new List<Task>();
            if (LooksLikeWeatherOrClothing(q))
                tasks.Add(AddWeather(bundle, place, cancellationToken));
            if (LooksLikeCurrency(q))
                tasks.Add(AddCurrency(bundle, question, cancellationToken));
            if (LooksLikeEncyclopedia(q) || LooksLikeNews(q) || LooksLikeTravel(q) || LooksLikePlace(q))
                tasks.Add(AddWikipedia(bundle, WikipediaTopic(question, q, place), cancellationToken));
            if (tasks.Count == 0 && !IsOperationsQuestion(q))
            {
                tasks.Add(AddWeather(bundle, place, cancellationToken));
                tasks.Add(AddWikipedia(bundle, WikipediaTopic(question, q, place), cancellationToken));
            }
            if (tasks.Count > 0)
            {
                try { await Task.WhenAll(tasks); }
                catch (Exception) when (!cancellationToken.IsCancellationRequested) { }
            }
            return bundle;
        }

        private async Task AddWeather(ResearchBundle bundle, string place, CancellationToken cancellationToken)
        {
            var client = _httpClientFactory.CreateClient("knowledge");
            var geoUrl = $"https://geocoding-api.open-meteo.com/v1/search?name={Uri.EscapeDataString(place)}&count=1&language=en&format=json";
            using var geoDoc = await GetJson(client, geoUrl, cancellationToken);
            var result = geoDoc?.RootElement.TryGetProperty("results", out var results) == true &&
                         results.ValueKind == JsonValueKind.Array && results.GetArrayLength() > 0
                ? results[0]
                : default(JsonElement?);
            var lat = result?.TryGetProperty("latitude", out var la) == true ? la.GetDouble() : -29.31;
            var lon = result?.TryGetProperty("longitude", out var lo) == true ? lo.GetDouble() : 27.48;
            var label = result?.TryGetProperty("name", out var nm) == true ? nm.GetString() : place;
            var country = result?.TryGetProperty("country", out var cy) == true ? cy.GetString() : "Lesotho";
            var tz = result?.TryGetProperty("timezone", out var tzEl) == true ? tzEl.GetString() : "Africa/Maseru";

            var weatherUrl =
                $"https://api.open-meteo.com/v1/forecast?latitude={lat.ToString(CultureInfo.InvariantCulture)}&longitude={lon.ToString(CultureInfo.InvariantCulture)}&current=temperature_2m,apparent_temperature,relative_humidity_2m,precipitation,weather_code,wind_speed_10m&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max&timezone={Uri.EscapeDataString(tz ?? "Africa/Maseru")}&forecast_days=3";
            using var weatherDoc = await GetJson(client, weatherUrl, cancellationToken);
            if (weatherDoc == null) return;
            var root = weatherDoc.RootElement;
            var current = root.GetProperty("current");
            var temp = current.GetProperty("temperature_2m").GetDouble();
            var feel = current.TryGetProperty("apparent_temperature", out var feelEl) ? feelEl.GetDouble() : temp;
            var humidity = current.TryGetProperty("relative_humidity_2m", out var humEl) ? humEl.GetInt32() : 0;
            var wind = current.TryGetProperty("wind_speed_10m", out var windEl) ? windEl.GetDouble() : 0;
            var code = current.TryGetProperty("weather_code", out var codeEl) ? codeEl.GetInt32() : 0;
            var daily = root.GetProperty("daily");
            var max = daily.GetProperty("temperature_2m_max")[0].GetDouble();
            var min = daily.GetProperty("temperature_2m_min")[0].GetDouble();
            var rain = daily.GetProperty("precipitation_probability_max")[0].GetInt32();
            bundle.Notes.Add(
                $"Live weather for {label}, {country}: {DescribeWeather(code)}, {temp:0}°C (feels {feel:0}°C), humidity {humidity}%, wind {wind:0} km/h. Today {min:0}–{max:0}°C, rain chance {rain}%.");
            bundle.Notes.Add(ClothingAdvice(temp, min, rain, label));
            bundle.Sources.Add("Open-Meteo");
        }

        private async Task AddCurrency(ResearchBundle bundle, string question, CancellationToken cancellationToken)
        {
            var client = _httpClientFactory.CreateClient("knowledge");
            var match = Regex.Match(question, @"\b([A-Z]{3})\b.*\b([A-Z]{3})\b", RegexOptions.IgnoreCase);
            var from = match.Success ? match.Groups[1].Value.ToUpperInvariant() : "USD";
            var to = match.Success ? match.Groups[2].Value.ToUpperInvariant() : "ZAR";
            if (to is "LSL" or "MALOTI") to = "ZAR";
            using var doc = await GetJson(client,
                $"https://api.frankfurter.app/latest?from={Uri.EscapeDataString(from)}&to={Uri.EscapeDataString(to)}",
                cancellationToken);
            if (doc == null) return;
            if (doc.RootElement.TryGetProperty("rates", out var rates) && rates.TryGetProperty(to, out var rate))
            {
                bundle.Notes.Add($"Live FX: 1 {from} = {rate.GetDouble():0.####} {to}. The loti (LSL) is pegged 1:1 with the South African rand (ZAR).");
                bundle.Sources.Add("Frankfurter / ECB");
            }
        }

        private async Task AddWikipedia(ResearchBundle bundle, string topic, CancellationToken cancellationToken)
        {
            var client = _httpClientFactory.CreateClient("knowledge");
            using var search = await GetJson(client,
                $"https://en.wikipedia.org/w/api.php?action=opensearch&search={Uri.EscapeDataString(topic)}&limit=1&namespace=0&format=json",
                cancellationToken);
            var title = topic;
            if (search != null && search.RootElement.ValueKind == JsonValueKind.Array &&
                search.RootElement.GetArrayLength() > 1 &&
                search.RootElement[1].ValueKind == JsonValueKind.Array &&
                search.RootElement[1].GetArrayLength() > 0)
            {
                title = search.RootElement[1][0].GetString() ?? topic;
            }
            using var summary = await GetJson(client,
                $"https://en.wikipedia.org/api/rest_v1/page/summary/{Uri.EscapeDataString(title.Replace(' ', '_'))}",
                cancellationToken);
            if (summary == null) return;
            if (summary.RootElement.TryGetProperty("extract", out var extract))
            {
                var text = extract.GetString();
                if (!string.IsNullOrWhiteSpace(text))
                {
                    bundle.Notes.Add($"Reference ({title}): {Trim(text, 700)}");
                    bundle.Sources.Add("Wikipedia");
                }
            }
        }

        private static string ComposeAnswer(string role, string question, List<EventBrief> events,
            PublicSystemProfileDto profile, ResearchBundle research)
        {
            var q = question.ToLowerInvariant();
            var parts = new List<string>();
            if (research.Notes.Count > 0)
                parts.Add(string.Join(" ", research.Notes));

            if (LooksLikeWeatherOrClothing(q) && research.Notes.Count == 0)
                parts.Add("I could not reach the live weather service just now. In Maseru (about 1,600 m) days can be mild and nights cold. Pack a light layer plus a warmer jacket, closed shoes, and a rain shell in the wet season (roughly October to April).");

            if (LooksLikeTravel(q) || LooksLikePlace(q))
                parts.Add(TravelBrief());
            if (LooksLikeLocal(q))
                parts.Add(LocalBrief());
            if (LooksLikeHospitality(q))
                parts.Add("Scenery Guesthouse and Scenery Travel and Tours host guests in Lesotho. Confirm rooms, transfers, dietary needs and pickup times with event enquiries. Formal events usually mean smart or smart-casual dress; highland tours need walking shoes and a warm layer.");
            if (LooksLikeHealth(q))
                parts.Add("Lesotho is high-altitude. Drink water, ease into activity, and carry any regular medication. For emergencies in Lesotho dial 112 or 123 where available, and tell event staff immediately. This is practical guidance, not a medical diagnosis.");
            if (LooksLikeNews(q) && !research.Notes.Exists(n => n.StartsWith("Reference", StringComparison.Ordinal)))
                parts.Add("I summarise public reference sources when they are reachable. For breaking news confirm with a primary outlet such as BBC, Reuters, or a Lesotho national broadcaster.");

            if (IsOperationsQuestion(q) || parts.Count == 0)
                parts.Add(OperationsAnswer(role, q, events, profile));

            if (research.Sources.Count > 0)
                parts.Add("Sources: " + string.Join(", ", research.Sources.Distinct()) + ".");
            return string.Join(" ", parts);
        }

        private static string OperationsAnswer(string role, string q, List<EventBrief> events,
            PublicSystemProfileDto profile)
        {
            if (q.Contains("pay") || q.Contains("mpesa") || q.Contains("ecocash") || q.Contains("bank") || q.Contains("proof"))
                return "Open My tickets, select Pay, choose an available event payment method, use the exact payment reference, and upload the required proof. Finance or the assigned approver verifies the amount and evidence before a ticket is issued.";
            if (q.Contains("ticket") || q.Contains("qr"))
                return "A QR ticket appears only after the request and payment are approved. Open My tickets to display or print it. The code accepts one successful check-in.";
            if (q.Contains("check") || q.Contains("selfie") || q.Contains("scan"))
                return "Staff may scan the approved QR at admission. Mobile or walk-in check-in is only open in the authorised window and needs the ticket owner's live selfie plus precise location inside the venue geofence.";
            if (q.Contains("evaluat") || q.Contains("feedback"))
                return "After verified attendance, open Evaluations. Each event sets its own feedback window and accepts one response per attendee.";
            if (q.Contains("role") || q.Contains("permission") || q.Contains("access") || q.Contains("login") || q.Contains("password"))
                return $"You are signed in as {role}. The portal shows only modules for that role. Password and access changes are made by the System Administrator and recorded in the audit log.";
            if (q.Contains("contact") || q.Contains("human") || q.Contains("help") || q.Contains("phone") || q.Contains("email"))
                return IsSystemQuestion(q)
                    ? $"For technical system support, call {profile.SystemSupportPhone} or email {profile.SystemSupportEmail}."
                    : $"For event, ticket, payment, venue or travel enquiries, call {profile.EventEnquiriesPhone} or email {profile.EventEnquiriesEmail}.";
            var eventLine = events.Count > 0
                ? " Current events: " + string.Join("; ", events.Select(e => $"{e.EventName} at {e.Venue} on {e.StartDate:dd MMM yyyy}")) + "."
                : "";
            return "I can help with tickets, payments, approvals, check-in, evaluations, access, weather, what to wear, travel into Lesotho, currency, local orientation, tourism and general reference questions." + eventLine;
        }

        private static string TravelBrief() =>
            "Most international guests enter Lesotho by road from South Africa (Maseru Bridge and other posts) or via Moshoeshoe I International Airport. Carry a valid passport; many nationalities receive a visitor endorsement, but confirm with Lesotho Immigration before travel. The loti is used; rands are widely accepted. Roads in the highlands can close in snow or heavy rain. Allow extra time for mountain transfers.";

        private static string LocalBrief() =>
            "Lesotho is the Mountain Kingdom, fully surrounded by South Africa. Official languages include Sesotho and English. Time zone is Africa/Maseru (SAST, UTC+2, no DST). Power is typically 220–240 V, type M plugs. A polite greeting is 'Lumela'. Maseru is the capital; highland districts are colder and more remote.";

        private static string ClothingAdvice(double temp, double min, int rain, string place)
        {
            var items = new List<string>();
            if (min < 8 || temp < 12) items.Add("a warm jacket or fleece and closed shoes");
            else if (temp < 18) items.Add("a light jacket or wrap for evening");
            else items.Add("breathable day clothes plus one layer for after sunset");
            if (rain >= 40) items.Add("a waterproof shell");
            items.Add("sun protection — highland UV is strong even when the air is cool");
            return $"What to wear in {place}: {string.Join("; ", items)}.";
        }

        private static string DescribeWeather(int code) => code switch
        {
            0 => "clear",
            1 or 2 => "mainly clear to partly cloudy",
            3 => "overcast",
            45 or 48 => "fog",
            51 or 53 or 55 => "drizzle",
            61 or 63 or 65 => "rain",
            71 or 73 or 75 => "snow",
            80 or 81 or 82 => "rain showers",
            95 or 96 or 99 => "thunderstorms",
            _ => "mixed conditions"
        };

        private static bool LooksLikeWeatherOrClothing(string q) =>
            ContainsAny(q, "weather", "temperature", "forecast", "rain", "snow", "wind", "hot", "cold", "wear",
                "jacket", "pack", "packing", "umbrella", "climate", "sunny", "storm", "degrees");

        private static bool LooksLikeCurrency(string q) =>
            ContainsAny(q, "currency", "exchange", "loti", "maloti", "rand", "usd", "forex", "how much is", "convert");

        private static bool LooksLikeTravel(string q) =>
            ContainsAny(q, "visa", "passport", "border", "airport", "flight", "transfer", "taxi", "drive",
                "road", "moshoeshoe", "maseru bridge", "enter lesotho", "travel", "arrive");

        private static bool LooksLikePlace(string q) =>
            ContainsAny(q, "where is", "maseru", "lesotho", "maloti", "sani", "katse", "thaba", "sehlabathebe");

        private static bool LooksLikeLocal(string q) =>
            ContainsAny(q, "sesotho", "language", "culture", "plug", "voltage", "timezone", "time zone",
                "lumela", "kingdom", "emergency", "sim card", "water");

        private static bool LooksLikeHospitality(string q) =>
            ContainsAny(q, "hotel", "guesthouse", "room", "breakfast", "dinner", "dietary", "menu",
                "dress code", "formal", "tour", "guide", "transfer", "pickup");

        private static bool LooksLikeHealth(string q) =>
            ContainsAny(q, "altitude", "sick", "hospital", "clinic", "medicine", "covid", "water safe", "safety");

        private static bool LooksLikeNews(string q) =>
            ContainsAny(q, "news", "current", "happening", "today in", "headline", "affairs", "politics");

        private static bool LooksLikeEncyclopedia(string q) =>
            q.StartsWith("what is") || q.StartsWith("who is") || q.StartsWith("when did") ||
            q.StartsWith("explain") || q.Contains("meaning of") || q.Contains("history of");

        private static bool IsOperationsQuestion(string q) =>
            ContainsAny(q, "ticket", "qr", "pay", "payment", "check-in", "checkin", "approval", "evaluat",
                "login", "password", "role", "attendee", "discount", "refund");

        private static bool IsSystemQuestion(string question)
        {
            var value = question.ToLowerInvariant();
            return ContainsAny(value, "login", "sign in", "password", "account locked", "failed to fetch",
                "software", "technical", "bug", "permission", "configuration", "dotnet", "xampp");
        }

        private static string WikipediaTopic(string original, string lower, string place)
        {
            if (LooksLikeNews(lower)) return "Lesotho";
            if (LooksLikeTravel(lower) || LooksLikeLocal(lower)) return "Lesotho";
            if (LooksLikeWeatherOrClothing(lower)) return place;
            var cleaned = Regex.Replace(original, @"[?!.]", " ").Trim();
            cleaned = Regex.Replace(cleaned, @"^(what is|what's|who is|where's|where is|tell me about|explain)\s+", "",
                RegexOptions.IgnoreCase);
            return string.IsNullOrWhiteSpace(cleaned) ? place : cleaned;
        }

        private static string? ExtractPlace(string question)
        {
            var match = Regex.Match(question, @"\b(?:in|at|for|near)\s+([A-Z][A-Za-z]+(?:\s+[A-Z][A-Za-z]+)?)", RegexOptions.IgnoreCase);
            if (match.Success) return match.Groups[1].Value.Trim();
            if (question.Contains("maseru", StringComparison.OrdinalIgnoreCase)) return "Maseru";
            if (question.Contains("lesotho", StringComparison.OrdinalIgnoreCase)) return "Maseru";
            return null;
        }

        private static string? FirstEventPlace(List<EventBrief> events) =>
            events.FirstOrDefault(e => !string.IsNullOrWhiteSpace(e.Venue))?.Venue;

        private static string TimeInMaseru()
        {
            try
            {
                var zone = TimeZoneInfo.FindSystemTimeZoneById("Africa/Maseru");
                return TimeZoneInfo.ConvertTime(DateTime.UtcNow, zone).ToString("dddd, dd MMM yyyy HH:mm") + " SAST";
            }
            catch
            {
                return DateTime.UtcNow.AddHours(2).ToString("dddd, dd MMM yyyy HH:mm") + " SAST";
            }
        }

        private async Task<JsonDocument?> GetJson(HttpClient client, string url, CancellationToken cancellationToken)
        {
            try
            {
                using var response = await client.GetAsync(url, cancellationToken);
                if (!response.IsSuccessStatusCode) return null;
                var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                return await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
                return null;
            }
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
                    var profile = JsonSerializer.Deserialize<PublicSystemProfileDto>(json, JsonOptions);
                    if (profile != null) return profile;
                }
                catch (JsonException) { }
            }
            return new PublicSystemProfileDto();
        }

        private static SupportAnswerDto Build(PublicSystemProfileDto profile, string answer, string mode,
            bool systemQuestion, List<string> sources) => new()
        {
            Answer = answer,
            Mode = mode,
            Sources = sources.Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
            EscalationLabel = systemQuestion ? "System support" : "Event enquiries",
            EscalationPhone = systemQuestion ? profile.SystemSupportPhone : profile.EventEnquiriesPhone,
            EscalationEmail = systemQuestion ? profile.SystemSupportEmail : profile.EventEnquiriesEmail,
            SystemSupportPhone = profile.SystemSupportPhone,
            SystemSupportEmail = profile.SystemSupportEmail,
            EventEnquiriesPhone = profile.EventEnquiriesPhone,
            EventEnquiriesEmail = profile.EventEnquiriesEmail
        };

        private static bool ContainsAny(string value, params string[] tokens) =>
            tokens.Any(token => value.Contains(token, StringComparison.Ordinal));

        private static string Trim(string value, int max) =>
            value.Length <= max ? value : value[..max].TrimEnd() + "…";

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

        private sealed class EventBrief
        {
            public string EventName { get; set; } = "";
            public string Description { get; set; } = "";
            public string Venue { get; set; } = "";
            public string VenueAddress { get; set; } = "";
            public DateTime StartDate { get; set; }
            public DateTime EndDate { get; set; }
            public string Status { get; set; } = "";
            public string ContactEmail { get; set; } = "";
            public string ContactPhone { get; set; } = "";
            public decimal? VenueLatitude { get; set; }
            public decimal? VenueLongitude { get; set; }
        }

        private sealed class ResearchBundle
        {
            public List<string> Notes { get; } = new();
            public List<string> Sources { get; } = new();
        }
    }
}
