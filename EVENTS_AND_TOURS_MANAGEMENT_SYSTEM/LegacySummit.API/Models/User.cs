using System.ComponentModel.DataAnnotations;

namespace LegacySummit.API.Models
{
    public class User
    {
        [Key]
        public int UserId { get; set; }

        [MaxLength(80)]
        public string Username { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;

        [MaxLength(40)]
        public string Role { get; set; } = SystemRoles.Client;

        [MaxLength(180)]
        public string Email { get; set; } = string.Empty;

        [MaxLength(160)]
        public string FullName { get; set; } = string.Empty;

        [MaxLength(40)]
        public string Phone { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? LastLoginAt { get; set; }
    }
}
