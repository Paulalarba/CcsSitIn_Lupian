using System.ComponentModel.DataAnnotations;

namespace ALARBA_SITIN_SYSTEM.ViewModels
{
    public class RewardAssignmentViewModel
    {
        [Required]
        public int SitInSessionId { get; set; }

        [Required]
        public string StudentId { get; set; } = string.Empty;

        [Range(0, int.MaxValue, ErrorMessage = "Points cannot be negative.")]
        public int PointsAwarded { get; set; } = 1;

        public bool HasViolation { get; set; }

        [StringLength(300)]
        public string? ViolationRemarks { get; set; }
    }
}
