using System.ComponentModel.DataAnnotations;

namespace ALARBA_SITIN_SYSTEM.ViewModels
{
    public class SessionActionViewModel
    {
        [Required]
        public string StudentId { get; set; } = string.Empty;

        public int? ReservationId { get; set; }

        [Required]
        public string LabName { get; set; } = string.Empty;

        [Required]
        public string SeatNumber { get; set; } = string.Empty;

        [Required]
        public string Purpose { get; set; } = string.Empty;

        [Required]
        public string LanguageUsed { get; set; } = string.Empty;

        public string? Notes { get; set; }
    }
}
