using System.ComponentModel.DataAnnotations;

namespace ALARBA_SITIN_SYSTEM.Models
{
    public class Announcement
    {
        public int Id { get; set; }

        [Required]
        public string Content { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public string PostedBy { get; set; } = "CCS Admin";
    }
}