using System.ComponentModel.DataAnnotations;

namespace ALARBA_SITIN_SYSTEM.Models
{
    public class LabPC
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string LabName { get; set; } = string.Empty;

        [Required]
        [StringLength(10)]
        public string PCNumber { get; set; } = string.Empty;

        public bool IsAvailable { get; set; } = true;
    }
}
