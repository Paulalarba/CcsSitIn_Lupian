using System.ComponentModel.DataAnnotations;

namespace ALARBA_SITIN_SYSTEM.ViewModels
{
    public class ReservationFormViewModel
    {
        [Required]
        [Display(Name = "Laboratory")]
        public string LabName { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        public DateTime ReservationDate { get; set; } = DateTime.Today.AddDays(1);

        [Required]
        [Display(Name = "Start time")]
        public TimeSpan StartTime { get; set; } = new(8, 0, 0);

        [Required]
        [Display(Name = "End time")]
        public TimeSpan EndTime { get; set; } = new(10, 0, 0);

        [Required(ErrorMessage = "Please select a programming language before submitting your reservation.")]
        [Display(Name = "Programming Language")]
        public string LanguageUsed { get; set; } = string.Empty;

        [Required]
        public string Purpose { get; set; } = string.Empty;

        public string? Notes { get; set; }

        [Required]
        [Display(Name = "Seat")]
        public string SeatNumber { get; set; } = string.Empty;
    }
}
