using ALARBA_SITIN_SYSTEM.Models;
using System.ComponentModel.DataAnnotations;

namespace ALARBA_SITIN_SYSTEM.ViewModels
{
    public class SitInViewModel
    {
        [Required(ErrorMessage = "ID Number is required")]
        [Display(Name = "ID Number")]
        public string IdNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a lab")]
        [Display(Name = "Laboratory")]
        public string Lab { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a programming language")]
        [Display(Name = "Programming Language")]
        public string LanguageUsed { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter the purpose of sit-in")]
        [Display(Name = "Purpose")]
        public string Purpose { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a seat")]
        [Display(Name = "Seat Number")]
        public string SeatNumber { get; set; } = string.Empty;

        public string? StudentFullName { get; set; }
        public int RemainingSessions { get; set; }

        public List<SitInSession> ActiveSessions { get; set; } = new();
        public List<SitInSession> PastSessions { get; set; } = new();
    }
}
