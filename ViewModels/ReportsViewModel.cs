using ALARBA_SITIN_SYSTEM.Models;

namespace ALARBA_SITIN_SYSTEM.ViewModels
{
    public class ReportsViewModel
    {
        public DateTime StartDate { get; set; } = DateTime.Today.AddDays(-30);
        public DateTime EndDate { get; set; } = DateTime.Today;
        public string? LabFilter { get; set; }
        public List<string> AvailableLabs { get; set; } = new();
        public List<string[]> Rows { get; set; } = new();
        public List<SitInSession> Sessions { get; set; } = new();
    }
}
