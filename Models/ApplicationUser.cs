using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations.Schema;

namespace ALARBA_SITIN_SYSTEM.Models
{
    public class ApplicationUser : IdentityUser
    {
        public const int DefaultSessionAllocation = 30;

        public string IdNumber { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string? MiddleName { get; set; }
        public string LastName { get; set; } = string.Empty;
        public string Course { get; set; } = string.Empty;
        public string YearLevel { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public int TotalSessions { get; set; } = DefaultSessionAllocation;
        public int RemainingSessions { get; set; } = DefaultSessionAllocation;
        public int TotalSessionsUsed { get; set; }
        public string? ProfilePicture { get; set; }
        public int Points { get; set; }
        public int RewardPoints { get; set; }
        public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;
        public DateTime? LastLoginAt { get; set; }

        [NotMapped]
        public string FullName => string.Join(" ", new[] { FirstName, MiddleName, LastName }
            .Where(value => !string.IsNullOrWhiteSpace(value)));
    }
}
