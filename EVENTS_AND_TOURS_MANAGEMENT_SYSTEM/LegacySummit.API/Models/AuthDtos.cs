using System.ComponentModel.DataAnnotations;

namespace LegacySummit.API.Models
{
    public class LoginDto
    {
        [Required]
        public string UsernameOrEmail { get; set; } = string.Empty;
        [Required]
        public string Password { get; set; } = string.Empty;
    }

    public class ClientAccountDto
    {
        [Required, MaxLength(80)]
        public string FirstName { get; set; } = string.Empty;
        [Required, MaxLength(80)]
        public string LastName { get; set; } = string.Empty;
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;
        [Required]
        public string Phone { get; set; } = string.Empty;
        [Required, MinLength(10)]
        public string Password { get; set; } = string.Empty;
        public string Organization { get; set; } = string.Empty;
        public string Position { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;
        public string? AgeGroup { get; set; }
        public string? Gender { get; set; }
    }

    public class StaffUserDto
    {
        [Required]
        public string FullName { get; set; } = string.Empty;
        [Required]
        public string Username { get; set; } = string.Empty;
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        [Required, MinLength(10)]
        public string Password { get; set; } = string.Empty;
        [Required]
        public string Role { get; set; } = string.Empty;
    }

    public class BootstrapAdminDto : StaffUserDto
    {
        [Required]
        public string SetupCode { get; set; } = string.Empty;
    }

    public class UpdateUserDto
    {
        public string FullName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }
}
