using System.ComponentModel.DataAnnotations;

namespace ALARBA_SITIN_SYSTEM.Models
{
    public class EditStudentViewModel
    {
        public string Id { get; set; } = string.Empty;

        [Display(Name = "ID Number")]
        public string IdNumber { get; set; } = string.Empty;
        public string? ProfilePicture { get; set; }

        [Required]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = string.Empty;

        [Display(Name = "Middle Name")]
        public string? MiddleName { get; set; }

        [Required]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Course")]
        public string Course { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Year Level")]
        public string YearLevel { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Address")]
        public string Address { get; set; } = string.Empty;

        [Required]
        [Range(0, 30)]
        [Display(Name = "Remaining Sessions")]
        public int RemainingSessions { get; set; }
    }
}