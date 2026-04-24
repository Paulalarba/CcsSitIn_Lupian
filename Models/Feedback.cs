using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ALARBA_SITIN_SYSTEM.Models
{
    public class Feedback
    {
        public int Id { get; set; }
        public int SitInSessionId { get; set; }
        public SitInSession? SitInSession { get; set; }

        [Required]
        public string StudentId { get; set; } = string.Empty;

        [ForeignKey(nameof(StudentId))]
        public ApplicationUser? Student { get; set; }

        public string? AdminId { get; set; }

        [Range(1, 5)]
        public int Rating { get; set; } = 5;

        [Required]
        [StringLength(600)]
        public string Comments { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
