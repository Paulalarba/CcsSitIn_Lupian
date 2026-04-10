using System.ComponentModel.DataAnnotations;
namespace ALARBA_SITIN_SYSTEM.Models
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "ID Number is required")]
        [StringLength(20, MinimumLength = 6, ErrorMessage = "ID Number must be between 6 and 20 characters")]
        [Display(Name = "ID Number")]
        public string IdNumber { get; set; } = string.Empty;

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

        [Required]
        [DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 6)]
        public string Password { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "Passwords do not match")]
        [Display(Name = "Confirm Password")]
        public string RepeatPassword { get; set; } = string.Empty;
    }
}
