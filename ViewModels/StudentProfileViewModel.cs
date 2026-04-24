using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace ALARBA_SITIN_SYSTEM.ViewModels
{
    public class StudentProfileViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string IdNumber { get; set; } = string.Empty;
        public string? CurrentProfilePicture { get; set; }

        [Display(Name = "Profile picture")]
        public IFormFile? ProfilePicture { get; set; }

        [Required]
        public string FirstName { get; set; } = string.Empty;

        public string? MiddleName { get; set; }

        [Required]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Course { get; set; } = string.Empty;

        [Required]
        public string YearLevel { get; set; } = string.Empty;

        [Required]
        public string Address { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Current password")]
        [DataType(DataType.Password)]
        public string CurrentPassword { get; set; } = string.Empty;

        [Display(Name = "New password")]
        [DataType(DataType.Password)]
        public string? NewPassword { get; set; }

        [Display(Name = "Confirm new password")]
        [DataType(DataType.Password)]
        [Compare(nameof(NewPassword))]
        public string? ConfirmNewPassword { get; set; }
    }
}
