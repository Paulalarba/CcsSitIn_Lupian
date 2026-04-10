using System.ComponentModel.DataAnnotations;

namespace ALARBA_SITIN_SYSTEM.Models
{
    public class SitInViewModel
    {
        [Required(ErrorMessage = "ID Number is required")]
        [Display(Name = "ID Number")]
        public string IdNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a lab")]
        [Display(Name = "Laboratory")]
        public string Lab { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a purpose")]
        [Display(Name = "Purpose")]
        public string Purpose { get; set; } = string.Empty;

        // Populated after ID lookup
        public string? StudentFullName { get; set; }
        public int RemainingSessions { get; set; }
    }
}