using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ALARBA_SITIN_SYSTEM.Models
{
    public class RewardPoint
    {
        public int Id { get; set; }

        [Required]
        public string StudentId { get; set; } = string.Empty;

        [ForeignKey(nameof(StudentId))]
        public ApplicationUser? Student { get; set; }

        public int? SitInSessionId { get; set; }
        public SitInSession? SitInSession { get; set; }
        public int Points { get; set; }

        [Required]
        [StringLength(120)]
        public string Source { get; set; } = string.Empty;

        [StringLength(300)]
        public string? Notes { get; set; }

        public bool IsManual { get; set; }
        public string? AwardedByAdminId { get; set; }
        public DateTime AwardedAt { get; set; } = DateTime.UtcNow;

        [NotMapped]
        public int PointsAwarded
        {
            get => Points;
            set => Points = value;
        }

        [NotMapped]
        public string Reason
        {
            get => Source;
            set => Source = value;
        }

        [NotMapped]
        public DateTime DateAwarded
        {
            get => AwardedAt;
            set => AwardedAt = value;
        }
    }
}
