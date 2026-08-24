using System.Security.Claims;

namespace LegacySummit.API.Services
{
    public static class ClaimsPrincipalExtensions
    {
        public static int GetUserId(this ClaimsPrincipal principal)
        {
            var value = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(value, out var id)
                ? id
                : throw new UnauthorizedAccessException("Authenticated user identifier is missing.");
        }
    }
}
