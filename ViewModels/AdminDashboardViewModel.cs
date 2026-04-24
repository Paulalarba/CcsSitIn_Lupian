using ALARBA_SITIN_SYSTEM.Models;

namespace ALARBA_SITIN_SYSTEM.ViewModels
{
    public class AdminDashboardViewModel
    {
        public List<DashboardCardViewModel> Stats { get; set; } = new();
        public List<Reservation> PendingReservations { get; set; } = new();
        public List<SitInSession> ActiveSessions { get; set; } = new();
        public List<Announcement> Announcements { get; set; } = new();
        public List<StudentListItemViewModel> Leaderboard { get; set; } = new();
        public Dictionary<string, int> LabUsage { get; set; } = new();
        public AnnouncementFormViewModel AnnouncementForm { get; set; } = new();
        public DashboardAnalyticsViewModel Analytics { get; set; } = new();

        public int TotalStudents => ParseStat("Total Students");
        public int CurrentlySitIn => ParseStat("Active Sit-Ins");
        public int TotalSitIn => ParseStat("Total Sit-Ins");
        public IReadOnlyList<Announcement> RecentAnnouncements => Announcements;

        private int ParseStat(string title)
        {
            var value = Stats.FirstOrDefault(item => item.Title == title)?.Value;
            return int.TryParse(value, out var parsed) ? parsed : 0;
        }
    }

    public class DashboardAnalyticsViewModel
    {
        public DateTime UpdatedAt { get; set; } = DateTime.Now;
        public List<string> TrendLabels { get; set; } = new();
        public List<int> SessionsTrend { get; set; } = new();
        public List<int> ReservationsTrend { get; set; } = new();
        public List<int> RewardsTrend { get; set; } = new();
        public List<string> LabLabels { get; set; } = new();
        public List<int> LabCounts { get; set; } = new();
        public List<string> ReservationStatusLabels { get; set; } = new();
        public List<int> ReservationStatusCounts { get; set; } = new();
        public List<string> LanguageLabels { get; set; } = new();
        public List<int> LanguageCounts { get; set; } = new();
        public string MostUsedLanguage { get; set; } = "None";
    }
}
