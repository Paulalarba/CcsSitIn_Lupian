using System.ComponentModel.DataAnnotations;

namespace ALARBA_SITIN_SYSTEM.ViewModels
{
    public class AnnouncementFormViewModel
    {
        public int? Id { get; set; }

        [Required]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Content { get; set; } = string.Empty;

        public string Audience { get; set; } = "All";
    }
}
