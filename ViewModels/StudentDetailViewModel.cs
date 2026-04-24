using ALARBA_SITIN_SYSTEM.Models;

namespace ALARBA_SITIN_SYSTEM.ViewModels
{
    public class StudentDetailViewModel
    {
        public ApplicationUser Student { get; set; } = new();
        public List<Reservation> Reservations { get; set; } = new();
        public List<SitInSession> Sessions { get; set; } = new();
        public List<Feedback> Feedback { get; set; } = new();
        public List<RewardPoint> RewardHistory { get; set; } = new();
    }
}
