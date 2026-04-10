using Microsoft.AspNetCore.Identity;

namespace ALARBA_SITIN_SYSTEM.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string IdNumber { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string? MiddleName { get; set; }
        public string LastName { get; set; } = string.Empty;
        public string Course { get; set; } = string.Empty;
        public string YearLevel { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public int RemainingSessions { get; set; } = 30;
        public string? ProfilePicture { get; set; }

    }
}