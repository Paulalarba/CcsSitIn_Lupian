using System.ComponentModel.DataAnnotations.Schema;

namespace ALARBA_SITIN_SYSTEM.Models
{
    public class SitInRecord
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        [ForeignKey("UserId")]
        public ApplicationUser? User { get; set; }
        public string Lab { get; set; } = string.Empty;
        public string? Purpose { get; set; }
        public DateTime TimeIn { get; set; } = DateTime.Now;
        public DateTime? TimeOut { get; set; }
        public string Status { get; set; } = "Ongoing"; // Ongoing / Done

        // --- NEW EVALUATION FIELDS ---
        public bool IsEvaluated { get; set; } = false;
        public bool HasViolation { get; set; } = false;
        public string? ViolationDetails { get; set; }
        public string? AdminFeedback { get; set; }
        public int PointsAwarded { get; set; } = 0;
    }
}
