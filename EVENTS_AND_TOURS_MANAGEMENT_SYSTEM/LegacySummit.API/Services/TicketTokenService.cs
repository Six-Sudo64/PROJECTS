using LegacySummit.API.Models;
using QRCoder;
using System.Security.Cryptography;
using System.Text;

namespace LegacySummit.API.Services
{
    public interface ITicketTokenService
    {
        string CreatePayload(Ticket ticket);
        bool TryValidate(string payload, out string ticketNumber);
        byte[] CreateQrPng(Ticket ticket);
    }

    public class TicketTokenService : ITicketTokenService
    {
        private readonly byte[] _key;

        public TicketTokenService(IConfiguration configuration)
        {
            var secret = configuration["Ticketing:QrSigningKey"] ?? configuration["JwtSettings:Secret"];
            if (string.IsNullOrWhiteSpace(secret) || secret.Length < 32)
                throw new InvalidOperationException("A ticket QR signing key of at least 32 characters is required.");

            _key = Encoding.UTF8.GetBytes(secret);
        }

        public string CreatePayload(Ticket ticket)
        {
            var body = $"SET{ticket.QrVersion}:{ticket.TicketNumber}";
            return $"{body}:{Sign(body)}";
        }

        public bool TryValidate(string payload, out string ticketNumber)
        {
            ticketNumber = string.Empty;
            if (string.IsNullOrWhiteSpace(payload)) return false;

            var parts = payload.Trim().Split(':');
            if (parts.Length != 3 ||
                (!parts[0].StartsWith("SET", StringComparison.Ordinal) &&
                 !parts[0].StartsWith("LLS", StringComparison.Ordinal))) return false;

            var body = $"{parts[0]}:{parts[1]}";
            var expected = Encoding.UTF8.GetBytes(Sign(body));
            var actual = Encoding.UTF8.GetBytes(parts[2]);
            if (expected.Length != actual.Length || !CryptographicOperations.FixedTimeEquals(expected, actual))
                return false;

            ticketNumber = parts[1];
            return true;
        }

        public byte[] CreateQrPng(Ticket ticket)
        {
            using var generator = new QRCodeGenerator();
            using var data = generator.CreateQrCode(CreatePayload(ticket), QRCodeGenerator.ECCLevel.Q);
            using var qr = new PngByteQRCode(data);
            return qr.GetGraphic(12);
        }

        private string Sign(string value)
        {
            using var hmac = new HMACSHA256(_key);
            return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(value)))[..24];
        }
    }
}
