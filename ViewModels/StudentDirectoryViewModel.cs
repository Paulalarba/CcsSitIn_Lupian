using ALARBA_SITIN_SYSTEM.Models;

namespace ALARBA_SITIN_SYSTEM.ViewModels
{
    public class StudentDirectoryViewModel
    {
        public string? SearchTerm { get; set; }
        public List<StudentListItemViewModel> Students { get; set; } = new();
        public List<ApplicationUser> TopStudents { get; set; } = new();
    }
}
