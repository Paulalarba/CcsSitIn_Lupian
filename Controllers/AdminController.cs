using ALARBA_SITIN_SYSTEM.Models;
using ALARBA_SITIN_SYSTEM.Models.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ALARBA_SITIN_SYSTEM.Controllers
{
    [Authorize(Roles = "Admin")]  // ← Only Admin role
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            // Get only users in Student role
            var students = await _userManager.GetUsersInRoleAsync("Student");

            var model = new AdminDashboardViewModel
            {
                TotalStudents = students.Count,
                CurrentlySitIn = 0,
                TotalSitIn = 0,
                RecentAnnouncements = await _db.Announcements
                    .OrderByDescending(a => a.CreatedAt)
                    .Take(5)
                    .ToListAsync()
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> PostAnnouncement(string content)
        {
            if (!string.IsNullOrWhiteSpace(content))
            {
                _db.Announcements.Add(new Announcement
                {
                    Content = content,
                    PostedBy = "CCS Admin",
                    CreatedAt = DateTime.Now
                });
                await _db.SaveChangesAsync();
                TempData["AnnouncementSuccess"] = "Announcement posted successfully!";
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> DeleteAnnouncement(int id)
        {
            var ann = await _db.Announcements.FindAsync(id);
            if (ann != null) { _db.Announcements.Remove(ann); await _db.SaveChangesAsync(); }
            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> GetStats()
        {
            var students = await _userManager.GetUsersInRoleAsync("Student");
            return Json(new
            {
                totalStudents = students.Count,
                currentlySitIn = 0,
                totalSitIn = 0
            });
        }

        public async Task<IActionResult> Students(string? search)
        {
            // Only fetch users with Student role
            var studentUsers = await _userManager.GetUsersInRoleAsync("Student");
            var query = studentUsers.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim().ToLower();
                query = query.Where(u =>
                    u.IdNumber.ToLower().Contains(search) ||
                    u.FirstName.ToLower().Contains(search) ||
                    u.LastName.ToLower().Contains(search) ||
                    u.Course.ToLower().Contains(search));
            }

            var students = query.OrderBy(u => u.LastName).ToList();
            ViewBag.Search = search;
            return View(students);
        }

        [HttpPost]
        public async Task<IActionResult> DeleteStudent(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user != null)
                await _userManager.DeleteAsync(user);

            TempData["StudentSuccess"] = "Student deleted successfully.";
            return RedirectToAction("Students");
        }

        [HttpPost]
        public async Task<IActionResult> ResetAllSessions()
        {
            var students = await _userManager.GetUsersInRoleAsync("Student");
            foreach (var u in students)
                u.RemainingSessions = 30;

            await _db.SaveChangesAsync();
            TempData["StudentSuccess"] = "All sessions have been reset to 30.";
            return RedirectToAction("Students");
        }

        [HttpGet]
        public async Task<IActionResult> EditStudent(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            var model = new EditStudentViewModel
            {
                Id = user.Id,
                IdNumber = user.IdNumber,
                FirstName = user.FirstName,
                MiddleName = user.MiddleName,
                LastName = user.LastName,
                Course = user.Course,
                YearLevel = user.YearLevel,
                Address = user.Address,
                RemainingSessions = user.RemainingSessions,
                ProfilePicture = user.ProfilePicture
            };
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> EditStudent(EditStudentViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await _userManager.FindByIdAsync(model.Id);
            if (user == null) return NotFound();

            user.FirstName = model.FirstName;
            user.MiddleName = model.MiddleName;
            user.LastName = model.LastName;
            user.Course = model.Course;
            user.YearLevel = model.YearLevel;
            user.Address = model.Address;
            user.RemainingSessions = model.RemainingSessions;

            await _userManager.UpdateAsync(user);
            TempData["StudentSuccess"] = "Student updated successfully.";
            return RedirectToAction("Students");
        }

        [HttpGet]
        public async Task<IActionResult> SearchStudents(string? search)
        {
            var studentUsers = await _userManager.GetUsersInRoleAsync("Student");
            var query = studentUsers.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim().ToLower();
                query = query.Where(u =>
                    u.IdNumber.ToLower().Contains(search) ||
                    u.FirstName.ToLower().Contains(search) ||
                    u.LastName.ToLower().Contains(search) ||
                    u.Course.ToLower().Contains(search));
            }

            var students = query
                .OrderBy(u => u.LastName)
                .Select(u => new {
                    u.Id,
                    u.IdNumber,
                    fullName = u.LastName + ", " + u.FirstName +
                               (u.MiddleName != null ? " " + u.MiddleName : ""),
                    u.YearLevel,
                    u.Course,
                    u.RemainingSessions,
                    profilePicture = u.ProfilePicture ?? ""  // ← add this
                })
                .ToList();

            return Json(students);
        }

        [HttpGet]
        public IActionResult SitIn()
        {
            return View(new SitInViewModel());
        }

        [HttpGet]
        public async Task<IActionResult> LookupStudent(string idNumber)
        {
            if (string.IsNullOrWhiteSpace(idNumber))
                return Json(new { found = false });

            var user = await _db.Users
                .FirstOrDefaultAsync(u => u.IdNumber == idNumber);

            if (user == null)
                return Json(new { found = false });

            // Make sure it's a student not admin
            if (!await _userManager.IsInRoleAsync(user, "Student"))
                return Json(new { found = false });

            return Json(new
            {
                found = true,
                fullName = $"{user.LastName}, {user.FirstName}" +
                           (user.MiddleName != null ? $" {user.MiddleName}" : ""),
                remainingSessions = user.RemainingSessions,
                course = user.Course,
                yearLevel = user.YearLevel
            });
        }

        [HttpPost]
        [HttpPost]
        public async Task<IActionResult> SitIn(SitInViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _db.Users
                .FirstOrDefaultAsync(u => u.IdNumber == model.IdNumber);

            if (user == null)
            {
                ModelState.AddModelError("IdNumber", "Student not found.");
                return View(model);
            }

            if (user.RemainingSessions <= 0)
            {
                ModelState.AddModelError("IdNumber", "Student has no remaining sessions.");
                return View(model);
            }

            // Deduct session
            user.RemainingSessions--;

            // ── Create sit-in record ──
            _db.SitInRecords.Add(new SitInRecord
            {
                UserId = user.Id,
                Lab = model.Lab,
                Purpose = model.Purpose,
                TimeIn = DateTime.Now,
                Status = "Ongoing"
            });

            await _db.SaveChangesAsync();

            TempData["SitInSuccess"] =
                $"{user.FirstName} {user.LastName} has been logged in to {model.Lab}.";
            return RedirectToAction("Index");
        }

        // ── Records page ──
        [HttpGet]
        public async Task<IActionResult> Records(
            string? search, string? lab, string? date, int page = 1)
        {
            const int pageSize = 10;

            var query = _db.SitInRecords
                .Include(r => r.User)
                .AsQueryable();

            // Filters
            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim().ToLower();
                query = query.Where(r =>
                    r.User!.IdNumber.ToLower().Contains(search) ||
                    r.User!.FirstName.ToLower().Contains(search) ||
                    r.User!.LastName.ToLower().Contains(search));
            }

            if (!string.IsNullOrWhiteSpace(lab))
                query = query.Where(r => r.Lab == lab);

            if (!string.IsNullOrWhiteSpace(date) &&
                DateTime.TryParse(date, out var parsedDate))
                query = query.Where(r => r.TimeIn.Date == parsedDate.Date);

            var totalRecords = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalRecords / (double)pageSize);

            var records = await query
                .OrderByDescending(r => r.TimeIn)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.Search = search;
            ViewBag.Lab = lab;
            ViewBag.Date = date;
            ViewBag.Page = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalRecords = totalRecords;

            return View(records);
        }

        // ── Timeout a student ──
        [HttpPost]
        public async Task<IActionResult> TimeOut(int id)
        {
            var record = await _db.SitInRecords.FindAsync(id);
            if (record != null && record.Status == "Ongoing")
            {
                record.TimeOut = DateTime.Now;
                record.Status = "Done";
                await _db.SaveChangesAsync();
            }
            return RedirectToAction("Records");
        }

        // ── Delete record ──
        [HttpPost]
        public async Task<IActionResult> DeleteRecord(int id)
        {
            var record = await _db.SitInRecords.FindAsync(id);
            if (record != null)
            {
                _db.SitInRecords.Remove(record);
                await _db.SaveChangesAsync();
            }
            TempData["RecordSuccess"] = "Record deleted.";
            return RedirectToAction("Records");
        }

        // ── Export to CSV ──
        [HttpGet]
        public async Task<IActionResult> ExportCsv(string? lab, string? date)
        {
            var query = _db.SitInRecords.Include(r => r.User).AsQueryable();

            if (!string.IsNullOrWhiteSpace(lab))
                query = query.Where(r => r.Lab == lab);

            if (!string.IsNullOrWhiteSpace(date) &&
                DateTime.TryParse(date, out var parsedDate))
                query = query.Where(r => r.TimeIn.Date == parsedDate.Date);

            var records = await query.OrderByDescending(r => r.TimeIn).ToListAsync();

            var csv = "Student ID,Name,Lab,Purpose,Time In,Time Out,Date,Status\n";
            foreach (var r in records)
            {
                csv += $"{r.User?.IdNumber}," +
                       $"\"{r.User?.LastName} {r.User?.FirstName}\"," +
                       $"{r.Lab}," +
                       $"{r.Purpose}," +
                       $"{r.TimeIn:hh:mm tt}," +
                       $"{(r.TimeOut.HasValue ? r.TimeOut.Value.ToString("hh:mm tt") : "Ongoing")}," +
                       $"{r.TimeIn:MMM dd yyyy}," +
                       $"{r.Status}\n";
            }

            var bytes = System.Text.Encoding.UTF8.GetBytes(csv);
            return File(bytes, "text/csv",
                $"sitin-records-{DateTime.Now:yyyy-MM-dd}.csv");
        }

    }
}