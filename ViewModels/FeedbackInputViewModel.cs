using System.ComponentModel.DataAnnotations;

namespace ALARBA_SITIN_SYSTEM.ViewModels
{
    public class FeedbackInputViewModel
    {
        [Required]
        public int SitInSessionId { get; set; }

        [Range(1, 5)]
        public int Rating { get; set; } = 5;

        [Required]
        public string Comments { get; set; } = string.Empty;

        [Range(0, 50)]
        public int AdditionalPoints { get; set; }
    }
}
