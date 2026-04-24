using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ALARBA_SITIN_SYSTEM.Models
{
    public class Admin
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [ForeignKey(nameof(UserId))]
        public ApplicationUser? User { get; set; }

        [StringLength(80)]
        public string Position { get; set; } = "Laboratory Administrator";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
