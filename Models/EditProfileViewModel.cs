using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace ALARBA_SITIN_SYSTEM.Models
{
    public class EditProfileViewModel
    {
        public string Id { get; set; } = string.Empty;

        [Display(Name = "ID Number")]
        public string IdNumber { get; set; } = string.Empty;

        // Current picture path — for preview
        public string? CurrentProfilePicture { get; set; }

        // New picture upload
        [Display(Name = "Profile Picture")]
        public IFormFile? ProfilePicture { get; set; }

        [Required]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = string.Empty;

        [Display(Name = "Middle Name")]
        public string? MiddleName { get; set; }

        [Required]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [Display(Name = "Email Address")]
        public string Email { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Course")]
        public string Course { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Year Level")]
        public string YearLevel { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Home Address")]
        public string Address { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 6)]
        [Display(Name = "New Password")]
        public string? NewPassword { get; set; }

        [DataType(DataType.Password)]
        [Compare("NewPassword", ErrorMessage = "Passwords do not match")]
        [Display(Name = "Confirm New Password")]
        public string? ConfirmNewPassword { get; set; }

        [DataType(DataType.Password)]
        [Required(ErrorMessage = "Current password is required to save changes")]
        [Display(Name = "Current Password")]
        public string CurrentPassword { get; set; } = string.Empty;
    }
}