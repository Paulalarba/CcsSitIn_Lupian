namespace ALARBA_SITIN_SYSTEM.Models
{
    public class AdminDashboardViewModel
    {
        public int TotalStudents { get; set; }
        public int CurrentlySitIn { get; set; }
        public int TotalSitIn { get; set; }
        public List<Announcement> RecentAnnouncements { get; set; } = new();
        public string NewAnnouncementContent { get; set; } = string.Empty;
    }
}