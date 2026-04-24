using System;

namespace ALARBA_SITIN_SYSTEM.Models
{
    public class LeaderboardStudentViewModel
    {
        public int Rank { get; set; }
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string IdNumber { get; set; } = string.Empty;
        public int TotalPoints { get; set; }
        public int SitInCount { get; set; }
        public DateTime? LastSitInDate { get; set; }
        public string Course { get; set; } = string.Empty;
    }

    public class LeaderboardViewModel
    {
        public List<LeaderboardStudentViewModel> Students { get; set; } = new();
        public List<LeaderboardStudentViewModel> TopThree { get; set; } = new();
        public string? SearchTerm { get; set; }
        public string? SortBy { get; set; } = "Points";
        public string? FilterCourse { get; set; }
    }
}
