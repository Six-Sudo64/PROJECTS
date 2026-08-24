namespace LegacySummit.API.Services
{
    public static class UploadSignatureValidator
    {
        public static bool Matches(byte[] content, string contentType) => contentType.ToLowerInvariant() switch
        {
            "image/jpeg" => StartsWith(content, 0xFF, 0xD8, 0xFF),
            "image/png" => StartsWith(content, 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A),
            "application/pdf" => StartsWith(content, 0x25, 0x50, 0x44, 0x46, 0x2D),
            _ => false
        };

        private static bool StartsWith(byte[] content, params byte[] signature) =>
            content.Length >= signature.Length && content.AsSpan(0, signature.Length).SequenceEqual(signature);
    }
}
