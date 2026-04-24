using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ALARBA_SITIN_SYSTEM.Models
{
    public class Student
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [ForeignKey(nameof(UserId))]
        public ApplicationUser? User { get; set; }

        [StringLength(100)]
        public string EmergencyContactName { get; set; } = "Not set";

        [StringLength(30)]
        public string EmergencyContactNumber { get; set; } = "Not set";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
