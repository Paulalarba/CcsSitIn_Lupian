using ALARBA_SITIN_SYSTEM.Models.Data;
using ALARBA_SITIN_SYSTEM.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ALARBA_SITIN_SYSTEM.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _db;

        public HomeController(ApplicationDbContext db)
        {
            _db = db;
        }

        public IActionResult Index() => View();

        public IActionResult About() => View();

        public async Task<IActionResult> Leaderboard()
        {
            var students = await _db.Students
                .Select(studentProfile => studentProfile.User!)
                .Select(user => new StudentListItemViewModel
                {
                    UserId = user.Id,
                    IdNumber = user.IdNumber,
                    FullName = (user.LastName + ", " + user.FirstName + (string.IsNullOrWhiteSpace(user.MiddleName) ? string.Empty : " " + user.MiddleName)).Trim(),
                    Course = user.Course,
                    YearLevel = user.YearLevel,
                    RemainingSessions = user.RemainingSessions,
                    SessionsUsed = user.TotalSessionsUsed,
                    Points = user.Points,
                    HasActiveSession = _db.SitInSessions.Any(session => session.StudentId == user.Id && session.Status == "Active")
                })
                .OrderByDescending(item => item.Points)
                .ThenBy(item => item.FullName)
                .ToListAsync();

            return View(students);
        }

        public IActionResult Error() => View();
    }
}
