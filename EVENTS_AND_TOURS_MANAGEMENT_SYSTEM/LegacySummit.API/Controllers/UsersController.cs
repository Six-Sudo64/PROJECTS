using LegacySummit.API.Data;
using LegacySummit.API.Models;
using LegacySummit.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LegacySummit.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = SystemRoles.SystemAdmin)]
    public class UsersController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IAuditService _audit;

        public UsersController(AppDbContext context, IAuditService audit)
        {
            _context = context;
            _audit = audit;
        }

        [HttpGet]
        public async Task<IActionResult> GetUsers()
        {
            var users = await _context.Users
                .OrderBy(u => u.FullName)
                .Select(u => new
                {
                    u.UserId, u.FullName, u.Username, u.Email, u.Phone,
                    u.Role, u.IsActive, u.CreatedAt, u.LastLoginAt
                })
                .ToListAsync();
            return Ok(new { roles = SystemRoles.StaffRoles, users });
        }

        [HttpPost]
        public async Task<IActionResult> Create(StaffUserDto dto)
        {
            if (!SystemRoles.StaffRoles.Contains(dto.Role, StringComparer.OrdinalIgnoreCase))
                return BadRequest(new { message = "Unknown staff role." });

            var email = dto.Email.Trim().ToLowerInvariant();
            var username = dto.Username.Trim();
            if (await _context.Users.AnyAsync(u => u.Email == email || u.Username == username))
                return Conflict(new { message = "Username or email is already in use." });

            var user = new User
            {
                FullName = dto.FullName.Trim(),
                Username = username,
                Email = email,
                Phone = dto.Phone.Trim(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                Role = dto.Role,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            await _audit.WriteAsync(User, HttpContext, "user.create", "User", user.UserId.ToString(),
                $"Created staff account {user.Username} with role {user.Role}.");
            return Ok(new { user.UserId, user.FullName, user.Username, user.Email, user.Phone, user.Role, user.IsActive });
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, UpdateUserDto dto)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound(new { message = "User not found." });
            if (!SystemRoles.IsKnown(dto.Role)) return BadRequest(new { message = "Unknown role." });
            if (id == User.GetUserId() && !dto.IsActive)
                return BadRequest(new { message = "You cannot deactivate your own account." });

            var previous = new { user.FullName, user.Phone, user.Role, user.IsActive };
            user.FullName = dto.FullName.Trim();
            user.Phone = dto.Phone.Trim();
            user.Role = dto.Role;
            user.IsActive = dto.IsActive;
            await _context.SaveChangesAsync();
            await _audit.WriteAsync(User, HttpContext, "user.update", "User", id.ToString(),
                $"Updated staff account {user.Username}.", new { previous, current = dto });
            return Ok(new { user.UserId, user.FullName, user.Username, user.Email, user.Phone, user.Role, user.IsActive });
        }
    }
}
