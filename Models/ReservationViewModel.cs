using System.ComponentModel.DataAnnotations;

namespace ALARBA_SITIN_SYSTEM.Models
{
    public class ReservationViewModel
    {
        [Required(ErrorMessage = "Student ID is required")]
        public string IdNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a laboratory")]
        public string Lab { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a date")]
        public DateTime ReservationDate { get; set; } = DateTime.Now;

        [Required(ErrorMessage = "Start time is required")]
        public TimeSpan StartTime { get; set; }

        [Required(ErrorMessage = "End time is required")]
        public TimeSpan EndTime { get; set; }
    }
}
