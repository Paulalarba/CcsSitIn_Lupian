namespace ALARBA_SITIN_SYSTEM.ViewModels
{
    public class StudentListItemViewModel
    {
        public string UserId { get; set; } = string.Empty;
        public string IdNumber { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Course { get; set; } = string.Empty;
        public string YearLevel { get; set; } = string.Empty;
        public int RemainingSessions { get; set; }
        public int SessionsUsed { get; set; }
        public int Points { get; set; }
        public bool HasActiveSession { get; set; }
    }
}
