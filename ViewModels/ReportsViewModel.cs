using ALARBA_SITIN_SYSTEM.Models;

namespace ALARBA_SITIN_SYSTEM.ViewModels
{
    public class ReportsViewModel
    {
        public string ReportType { get; set; } = "Sessions";
        public DateTime StartDate { get; set; } = DateTime.Today.AddDays(-30);
        public DateTime EndDate { get; set; } = DateTime.Today;
        public string? SearchTerm { get; set; }
        public List<string[]> Rows { get; set; } = new();
        public List<Reservation> Reservations { get; set; } = new();
        public List<SitInSession> Sessions { get; set; } = new();
        public List<RewardPoint> Rewards { get; set; } = new();
    }
}
