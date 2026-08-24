using LegacySummit.API.Data;
using LegacySummit.API.Models;
using LegacySummit.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace LegacySummit.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IAuthTokenService _tokens;
        private readonly IAuditService _audit;
        private readonly IConfiguration _configuration;

        public AuthController(AppDbContext context, IAuthTokenService tokens,
            IAuditService audit, IConfiguration configuration)
        {
            _context = context;
            _tokens = tokens;
            _audit = audit;
            _configuration = configuration;
        }

        [HttpGet("setup-status")]
        [AllowAnonymous]
        public async Task<IActionResult> SetupStatus()
        {
            var hasAdmin = await _context.Users.AnyAsync(u => u.Role == SystemRoles.SystemAdmin);
            return Ok(new
            {
                setupRequired = !hasAdmin,
                setupCodeConfigured = !string.IsNullOrWhiteSpace(_configuration["Bootstrap:AdminSetupCode"])
            });
        }

        [HttpPost("bootstrap-admin")]
        [AllowAnonymous]
        [EnableRateLimiting("authentication")]
        public async Task<IActionResult> BootstrapAdmin(BootstrapAdminDto dto)
        {
            if (await _context.Users.AnyAsync(u => u.Role == SystemRoles.SystemAdmin))
                return Conflict(new { message = "System administration has already been configured." });

            var expected = _configuration["Bootstrap:AdminSetupCode"];
            if (string.IsNullOrWhiteSpace(expected))
                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    new { message = "The one-time setup code has not been configured for this environment." });
            if (!SecureEquals(expected, dto.SetupCode))
                return Unauthorized(new { message = "The one-time setup code is incorrect." });

            if (await UserExists(dto.Username, dto.Email))
                return Conflict(new { message = "A user with that username or email already exists." });

            var user = BuildStaffUser(dto, SystemRoles.SystemAdmin);
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            await _audit.WriteAsync(null, HttpContext, "system.bootstrap", "User", user.UserId.ToString(),
                "The initial system administrator account was created.");

            return Ok(CreateAuthResponse(user));
        }

        [HttpPost("client-register")]
        [AllowAnonymous]
        [EnableRateLimiting("authentication")]
        public async Task<IActionResult> RegisterClient(ClientAccountDto dto)
        {
            var email = dto.Email.Trim().ToLowerInvariant();
            if (await _context.Users.AnyAsync(u => u.Email == email))
            {
                return Conflict(new { message = "An account already exists for this email address." });
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();
            var user = new User
            {
                Username = email,
                Email = email,
                FullName = $"{dto.FirstName.Trim()} {dto.LastName.Trim()}".Trim(),
                Phone = dto.Phone.Trim(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                Role = SystemRoles.Client,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            await _audit.WriteAsync(null, HttpContext, "client.register", "User", user.UserId.ToString(),
                $"Client account created for {email}. Attendee record will be created upon first ticket purchase.");

            return Ok(CreateAuthResponse(user));
        }

        [HttpPost("login")]
        [AllowAnonymous]
        [EnableRateLimiting("authentication")]
        public async Task<IActionResult> Login(LoginDto dto)
        {
            var identifier = dto.UsernameOrEmail.Trim().ToLowerInvariant();
            var user = await _context.Users.FirstOrDefaultAsync(u =>
                u.Username.ToLower() == identifier || u.Email.ToLower() == identifier);

            if (user == null || !user.IsActive || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
                return Unauthorized(new { message = "Invalid username/email or password." });

            user.LastLoginAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            await _audit.WriteAsync(new System.Security.Claims.ClaimsPrincipal(
                    new System.Security.Claims.ClaimsIdentity(new[]
                    {
                        new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier, user.UserId.ToString()),
                        new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Name, user.FullName),
                        new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Role, user.Role)
                    }, "login")),
                HttpContext, "auth.login", "User", user.UserId.ToString(), "User signed in.");

            return Ok(CreateAuthResponse(user));
        }

        [HttpGet("me")]
        [Authorize]
        public async Task<IActionResult> Me()
        {
            var userId = User.GetUserId();
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);
            if (user == null || !user.IsActive) return Unauthorized();

            var attendee = await _context.Attendees
                .Where(a => a.UserId == userId)
                .Select(a => new
                {
                    a.AttendeeId, a.FirstName, a.LastName, a.Email, a.Phone,
                    a.Organization, a.Position, a.Country, a.AgeGroup, a.Gender
                })
                .FirstOrDefaultAsync();

            return Ok(new
            {
                user.UserId, user.Username, user.Email, user.FullName, user.Phone,
                user.Role, user.IsActive, attendee
            });
        }

        private async Task<bool> UserExists(string username, string email)
        {
            var normalizedUsername = username.Trim().ToLowerInvariant();
            var normalizedEmail = email.Trim().ToLowerInvariant();
            return await _context.Users.AnyAsync(u =>
                u.Username.ToLower() == normalizedUsername || u.Email.ToLower() == normalizedEmail);
        }

        private static User BuildStaffUser(StaffUserDto dto, string role) => new()
        {
            FullName = dto.FullName.Trim(),
            Username = dto.Username.Trim(),
            Email = dto.Email.Trim().ToLowerInvariant(),
            Phone = dto.Phone.Trim(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            Role = role,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        private object CreateAuthResponse(User user, int? attendeeId = null) => new
        {
            token = _tokens.CreateToken(user),
            expiresInSeconds = 28800,
            user = new
            {
                user.UserId, user.Username, user.Email, user.FullName,
                user.Phone, user.Role, attendeeId
            }
        };

        private static bool SecureEquals(string expected, string actual)
        {
            var left = Encoding.UTF8.GetBytes(expected);
            var right = Encoding.UTF8.GetBytes(actual ?? string.Empty);
            return left.Length == right.Length && CryptographicOperations.FixedTimeEquals(left, right);
        }
    }
}
