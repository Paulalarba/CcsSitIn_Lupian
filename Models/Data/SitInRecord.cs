using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ALARBA_SITIN_SYSTEM.Models
{
    public class SitInRecord
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [ForeignKey("UserId")]
        public ApplicationUser? User { get; set; }

        [Required]
        public string Lab { get; set; } = string.Empty;

        public string? Purpose { get; set; }

        public DateTime TimeIn { get; set; } = DateTime.Now;

        public DateTime? TimeOut { get; set; }

        public string Status { get; set; } = "Ongoing"; // Ongoing / Done
    }
}