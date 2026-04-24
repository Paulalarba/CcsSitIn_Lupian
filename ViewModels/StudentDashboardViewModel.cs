using ALARBA_SITIN_SYSTEM.Models;

namespace ALARBA_SITIN_SYSTEM.ViewModels
{
    public class StudentDashboardViewModel
    {
        public ApplicationUser Student { get; set; } = new();
        public List<DashboardCardViewModel> Stats { get; set; } = new();
        public List<Announcement> Announcements { get; set; } = new();
        public List<LabRule> LabRules { get; set; } = new();
        public List<Reservation> Reservations { get; set; } = new();
        public List<SitInSession> SessionHistory { get; set; } = new();
        public List<Feedback> Feedback { get; set; } = new();
        public List<RewardPoint> RewardTimeline { get; set; } = new();
        public List<NotificationItem> Notifications { get; set; } = new();
        public ReservationFormViewModel ReservationForm { get; set; } = new();
    }
}
