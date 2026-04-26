using ALARBA_SITIN_SYSTEM.Models;
using ALARBA_SITIN_SYSTEM.Models.Data;
using ALARBA_SITIN_SYSTEM.Services;
using ALARBA_SITIN_SYSTEM.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ALARBA_SITIN_SYSTEM.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private const int SessionsPerRewardPoint = 30;

        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ReportExportService _reportExportService;

        public AdminController(
            ApplicationDbContext db,
            UserManager<ApplicationUser> userManager,
            ReportExportService reportExportService)
        {
            _db = db;
            _userManager = userManager;
            _reportExportService = reportExportService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var pendingResList = await _db.Reservations
                .Include(item => item.Student)
                .Where(item => item.Status == "Pending")
                .OrderBy(item => item.ReservationDate)
                .Take(8)
                .ToListAsync();

            var viewModel = new AdminDashboardViewModel
            {
                PendingReservations = pendingResList.OrderBy(item => item.StartTime).ToList(),
                Announcements = await _db.Announcements
                    .OrderByDescending(item => item.CreatedAt)
                    .Take(6)
                    .ToListAsync(),
                Leaderboard = await BuildStudentDirectoryQuery()
                    .OrderByDescending(item => item.Points)
                    .ThenBy(item => item.FullName)
                    .Take(5)
                    .ToListAsync(),
                LabUsage = await _db.SitInSessions
                    .GroupBy(item => item.LabName)
                    .Select(group => new { Lab = group.Key, Count = group.Count() })
                    .OrderByDescending(item => item.Count)
                    .ToDictionaryAsync(item => item.Lab, item => item.Count),
                AnnouncementForm = new AnnouncementFormViewModel(),
                Analytics = await BuildDashboardAnalyticsAsync()
            };

            viewModel.Stats.AddRange(await BuildDashboardStatsAsync());

            return View(viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> DashboardAnalytics()
        {
            var stats = await BuildDashboardStatsAsync();
            var analytics = await BuildDashboardAnalyticsAsync();

            return Json(new
            {
                stats = stats.Select(item => new
                {
                    item.Title,
                    item.Value,
                    item.Subtitle
                }),
                analytics
            });
        }

        [HttpGet]
        public async Task<IActionResult> Students(string? search)
        {
            var query = BuildStudentDirectoryQuery();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var lowered = search.Trim().ToLower();
                query = query.Where(item =>
                    item.IdNumber.ToLower().Contains(lowered) ||
                    item.FullName.ToLower().Contains(lowered) ||
                    item.Course.ToLower().Contains(lowered));
            }

            var model = new StudentDirectoryViewModel
            {
                SearchTerm = search,
                Students = await query.OrderBy(item => item.FullName).ToListAsync(),
                TopStudents = (await _userManager.GetUsersInRoleAsync("Student")).ToList()
            };

            model.TopStudents = model.TopStudents
                .OrderByDescending(item => item.Points)
                .Take(3)
                .ToList();

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> StudentDetails(string id)
        {
            var student = await _userManager.FindByIdAsync(id);
            if (student == null)
            {
                return NotFound();
            }

            NormalizeStudentSessionState(student);

            var sessionList = await _db.SitInSessions
                .Where(item => item.StudentId == id)
                .ToListAsync();

            var model = new StudentDetailViewModel
            {
                Student = student,
                Reservations = await _db.Reservations
                    .Where(item => item.StudentId == id)
                    .OrderByDescending(item => item.CreatedAt)
                    .ToListAsync(),
                Sessions = sessionList.OrderByDescending(item => item.TimeIn).ToList(), 
                Feedback = await _db.Feedback
                    .Where(item => item.StudentId == id)
                    .Include(item => item.SitInSession)
                    .OrderByDescending(item => item.CreatedAt)
                    .ToListAsync(),
                RewardHistory = await _db.RewardPoints
                    .Where(item => item.StudentId == id)
                    .OrderByDescending(item => item.AwardedAt)
                    .ToListAsync()
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Reservations()
        {
            var reservations = await _db.Reservations
                .Include(item => item.Student)
                .OrderBy(item => item.Status == "Pending" ? 0 : 1)
                .ThenBy(item => item.ReservationDate)
                .ToListAsync();

            reservations = reservations
                .OrderBy(item => item.Status == "Pending" ? 0 : 1)
                .ThenBy(item => item.ReservationDate)
                .ThenBy(item => item.StartTime)
                .ToList();

            return View(reservations);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReviewReservation(int id, string decision, string? remarks)
        {
            var reservation = await _db.Reservations
                .Include(item => item.Student)
                .FirstOrDefaultAsync(item => item.Id == id);
            var admin = await _userManager.GetUserAsync(User);

            if (reservation == null || admin == null)
            {
                return NotFound();
            }

            var normalizedDecision = decision?.Trim();
            if (normalizedDecision != "Approve" && normalizedDecision != "Deny")
            {
                TempData["ErrorMessage"] = "Invalid reservation decision.";
                return RedirectToAction(nameof(Reservations));
            }

            if (reservation.Status != "Pending")
            {
                TempData["ErrorMessage"] = "Only pending reservations can be reviewed.";
                return RedirectToAction(nameof(Reservations));
            }

            if (normalizedDecision == "Approve")
            {
                // 1. Extract properties into local variables first
                var resId         = reservation.Id;
                var resLabName    = reservation.LabName;
                var resSeatNumber = reservation.SeatNumber;
                var resStartTime  = reservation.StartTime;
                var resEndTime    = reservation.EndTime;
                var dateStart     = reservation.ReservationDate.Date;
                var dateEnd       = dateStart.AddDays(1);

                // 2. Use those local variables inside the AnyAsync query
                var hasConflict = await _db.Reservations.AnyAsync(item =>
                    item.Id != resId &&
                    item.LabName == resLabName &&
                    item.SeatNumber == resSeatNumber &&
                    item.ReservationDate >= dateStart &&
                    item.ReservationDate < dateEnd &&
                    item.Status != "Denied" &&
                    item.Status != "Cancelled" &&
                    resStartTime < item.EndTime &&
                    resEndTime > item.StartTime);

                if (hasConflict)
                {
                    TempData["ErrorMessage"] = "This reservation now conflicts with another approved or active schedule.";
                    return RedirectToAction(nameof(Reservations));
                }
            }

            reservation.Status = normalizedDecision == "Approve" ? "Approved" : "Denied";
            reservation.ReviewRemarks = string.IsNullOrWhiteSpace(remarks)
                ? (normalizedDecision == "Approve" ? "Approved by admin." : "Denied by admin.")
                : remarks.Trim();
            reservation.ReviewedAt = DateTime.UtcNow;
            reservation.ReviewedByAdminId = admin.Id;

            await AddNotificationAsync(
                reservation.StudentId,
                normalizedDecision == "Approve" ? "Reservation approved" : "Reservation denied",
                $"{reservation.LabName} on {reservation.ReservationDate:MMM dd, yyyy}: {reservation.ReviewRemarks}",
                normalizedDecision == "Approve" ? "Success" : "Warning");

            await _db.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Reservation {reservation.Status.ToLower()} successfully.";
            return RedirectToAction(nameof(Reservations));
        }

        // FIXED: Changed from Sessions() to SitIn() to match your view SitIn.cshtml
                [HttpGet]
                public async Task<IActionResult> SitIn()
                {
            // This provides the dropdown options if needed, 
            // although your SitIn.cshtml uses JS for ID lookup
            ViewBag.StudentOptions = await BuildStudentDirectoryQuery()
                .OrderBy(item => item.FullName)
                .ToListAsync();

            // REMOVE the logic that fetches the list of sessions (the List<SitInSession>)
            // because the SitIn.cshtml view is a FORM, not a TABLE.

            // FIX: Pass a NEW instance of the ViewModel instead of a list of sessions
            return View(new SitInViewModel()); 
        }

        [HttpGet]
        public async Task<IActionResult> LookupStudent(string idNumber)
        {
            if (string.IsNullOrWhiteSpace(idNumber))
            {
                return Json(new { found = false });
            }

            var student = await _userManager.Users
                .FirstOrDefaultAsync(item => item.IdNumber == idNumber.Trim());

            if (student == null)
            {
                return Json(new { found = false });
            }

            NormalizeStudentSessionState(student);

            return Json(new
            {
                found = true,
                studentId = student.Id,
                fullName = student.FullName,
                course = student.Course,
                yearLevel = student.YearLevel,
                remainingSessions = student.RemainingSessions
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SitIn(SitInViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Complete the sit-in form before starting a session.";
                return RedirectToAction(nameof(SitIn));
            }

            var student = await _userManager.Users
                .FirstOrDefaultAsync(item => item.IdNumber == model.IdNumber.Trim());
            if (student == null)
            {
                TempData["ErrorMessage"] = "No student was found for the supplied ID number.";
                return RedirectToAction(nameof(SitIn));
            }

            return await StartSession(new SessionActionViewModel
            {
                StudentId = student.Id,
                LabName = model.Lab,
                Purpose = "Sit-in session",
                LanguageUsed = model.LanguageUsed
            });
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StartSession(SessionActionViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Select a student, lab, and purpose before starting the session.";
                return RedirectToAction(nameof(SitIn)); // FIXED: Redirect to SitIn
            }

            var student = await _userManager.FindByIdAsync(model.StudentId);
            var admin = await _userManager.GetUserAsync(User);
            if (student == null || admin == null)
            {
                return NotFound();
            }

            NormalizeStudentSessionState(student);

            if (student.RemainingSessions <= 0)
            {
                TempData["ErrorMessage"] = "The selected student has no remaining sit-in sessions.";
                return RedirectToAction(nameof(SitIn)); // FIXED: Redirect to SitIn
            }

            var hasActiveSession = await _db.SitInSessions.AnyAsync(item => item.StudentId == student.Id && item.Status == "Active");
            if (hasActiveSession)
            {
                TempData["ErrorMessage"] = "That student already has an active sit-in session.";
                return RedirectToAction(nameof(SitIn)); // FIXED: Redirect to SitIn
            }

            var session = new SitInSession
            {
                StudentId = student.Id,
                ReservationId = model.ReservationId,
                LabName = model.LabName,
                Purpose = model.Purpose,
                LanguageUsed = model.LanguageUsed,
                Notes = model.Notes,
                Status = "Active",
                TimeIn = DateTime.UtcNow,
                ApprovedAt = DateTime.UtcNow,
                ApprovedByAdminId = admin.Id
            };

            student.RemainingSessions -= 1;
            student.TotalSessionsUsed += 1;
            _db.SitInSessions.Add(session);
            await _db.SaveChangesAsync();

            if (model.ReservationId.HasValue)
            {
                var reservation = await _db.Reservations.FindAsync(model.ReservationId.Value);
                if (reservation != null)
                {
                    reservation.Status = "InProgress";
                    reservation.SitInSessionId = session.Id;
                }
            }

            await AddNotificationAsync(student.Id, "Sit-in started", $"Your session in {model.LabName} has been started by the laboratory admin.", "Info");
            await _db.SaveChangesAsync();

            TempData["SuccessMessage"] = "Sit-in session started.";
            return RedirectToAction(nameof(SitIn)); // FIXED: Redirect to SitIn
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EndSession(int id)
        {
            var session = await _db.SitInSessions.Include(item => item.Student).FirstOrDefaultAsync(item => item.Id == id);
            if (session == null || session.Student == null)
            {
                return NotFound();
            }

            if (session.Status != "Active")
            {
                TempData["ErrorMessage"] = "Only active sessions can be ended.";
                return RedirectToAction(nameof(SitIn)); // FIXED: Redirect to SitIn
            }

            session.TimeOut = DateTime.UtcNow;
            session.Status = "Completed";
            session.PointsAwarded = 0;

            if (session.ReservationId.HasValue)
            {
                var reservation = await _db.Reservations.FindAsync(session.ReservationId.Value);
                if (reservation != null)
                {
                    reservation.Status = "Completed";
                    reservation.ReviewedAt = DateTime.UtcNow;
                    reservation.ReviewRemarks = "Session completed.";
                }
            }

            await AddNotificationAsync(
                session.StudentId,
                "Sit-in completed",
                $"Your sit-in in {session.LabName} has been closed. Reward evaluation is pending.",
                "Info");
            await _db.SaveChangesAsync();

            TempData["SuccessMessage"] = "Session ended. You can now evaluate the session for rewards.";
            return RedirectToAction(nameof(SitIn)); // FIXED: Redirect to SitIn
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitFeedback(FeedbackInputViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Feedback submission is incomplete.";
                return RedirectToAction(nameof(SitIn)); // FIXED: Redirect to SitIn
            }

            var admin = await _userManager.GetUserAsync(User);
            var session = await _db.SitInSessions.Include(item => item.Student).FirstOrDefaultAsync(item => item.Id == model.SitInSessionId);
            if (admin == null || session == null || session.Student == null)
            {
                return NotFound();
            }

            _db.Feedback.Add(new Feedback
            {
                SitInSessionId = session.Id,
                StudentId = session.StudentId,
                AdminId = admin.Id,
                Rating = model.Rating,
                Comments = model.Comments,
                CreatedAt = DateTime.UtcNow
            });

            await AddNotificationAsync(session.StudentId, "New feedback received", model.Comments, "Info");
            await _db.SaveChangesAsync();

            TempData["SuccessMessage"] = "Feedback saved successfully.";
            return RedirectToAction(nameof(SitIn)); // FIXED: Redirect to SitIn
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GiveReward(RewardAssignmentViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Reward submission is invalid.";
                return RedirectToAction(nameof(StudentDetails), new { id = model.StudentId });
            }

            var student = await _userManager.FindByIdAsync(model.StudentId);
            var admin = await _userManager.GetUserAsync(User);
            if (student == null || admin == null)
            {
                return NotFound();
            }

            var session = await _db.SitInSessions
                .Include(item => item.Student)
                .FirstOrDefaultAsync(item => item.Id == model.SitInSessionId && item.StudentId == model.StudentId);

            if (session == null || session.Student == null)
            {
                TempData["ErrorMessage"] = "The selected sit-in session was not found.";
                return RedirectToAction(nameof(StudentDetails), new { id = model.StudentId });
            }

            NormalizeStudentSessionState(session.Student);

            if (session.Status != "Completed")
            {
                TempData["ErrorMessage"] = "Rewards can only be given after a completed sit-in session.";
                return RedirectToAction(nameof(StudentDetails), new { id = model.StudentId });
            }

            if (session.IsRewardEvaluated || await _db.RewardPoints.AnyAsync(item => item.SitInSessionId == session.Id))
            {
                TempData["ErrorMessage"] = "This session has already been evaluated for rewards.";
                return RedirectToAction(nameof(StudentDetails), new { id = model.StudentId });
            }

            session.HasViolation = model.HasViolation;
            session.ViolationRemarks = string.IsNullOrWhiteSpace(model.ViolationRemarks) ? null : model.ViolationRemarks.Trim();
            session.IsRewardEvaluated = true;
            session.RewardEvaluatedAt = DateTime.UtcNow;

            if (model.HasViolation)
            {
                session.PointsAwarded = 0;
                await AddNotificationAsync(
                    student.Id,
                    "Reward evaluation completed",
                    $"Your sit-in in {session.LabName} was marked with a rule violation, so no reward point was granted.",
                    "Warning");
            }
            else
            {
                if (model.PointsAwarded <= 0)
                {
                    TempData["ErrorMessage"] = "Points must be greater than zero when there are no violations.";
                    return RedirectToAction(nameof(StudentDetails), new { id = model.StudentId });
                }

                var additionalSessions = model.PointsAwarded * SessionsPerRewardPoint;
                session.PointsAwarded = model.PointsAwarded;
                student.RewardPoints += model.PointsAwarded;
                student.Points = student.RewardPoints;
                student.TotalSessions += additionalSessions;
                student.RemainingSessions += additionalSessions;

                _db.RewardPoints.Add(new RewardPoint
                {
                    StudentId = student.Id,
                    SitInSessionId = session.Id,
                    Points = model.PointsAwarded,
                    Source = "No violation",
                    Notes = $"Converted to {additionalSessions} additional sessions.",
                    IsManual = true,
                    AwardedByAdminId = admin.Id,
                    AwardedAt = DateTime.UtcNow
                });

                await AddNotificationAsync(
                    student.Id,
                    "Reward points awarded",
                    $"{model.PointsAwarded} reward point(s) were added for your clean sit-in session. {additionalSessions} additional session(s) are now available.",
                    "Success");
            }

            await _db.SaveChangesAsync();

            TempData["SuccessMessage"] = model.HasViolation
                ? "Session evaluated with violations. No points were awarded."
                : "Reward granted and converted into additional sessions.";
            return RedirectToAction(nameof(StudentDetails), new { id = model.StudentId });
        }

        [HttpGet]
        public async Task<IActionResult> Leaderboard()
        {
            var students = await BuildStudentDirectoryQuery()
                .OrderByDescending(item => item.Points)
                .ThenBy(item => item.FullName)
                .ToListAsync();

            return View(students);
        }

        [HttpGet]
        public async Task<IActionResult> Announcements()
        {
            var announcements = await _db.Announcements
                .OrderByDescending(item => item.CreatedAt)
                .ToListAsync();

            return View(announcements);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveAnnouncement(AnnouncementFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Announcement details are required.";
                return RedirectToAction(nameof(Announcements));
            }

            var admin = await _userManager.GetUserAsync(User);
            if (admin == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (model.Id.HasValue)
            {
                var existing = await _db.Announcements.FindAsync(model.Id.Value);
                if (existing == null)
                {
                    return NotFound();
                }

                existing.Title = model.Title;
                existing.Content = model.Content;
                existing.Audience = model.Audience;
                existing.UpdatedAt = DateTime.UtcNow;
            }
            else
            {
                _db.Announcements.Add(new Announcement
                {
                    Title = model.Title,
                    Content = model.Content,
                    Audience = model.Audience,
                    PostedBy = admin.FullName,
                    AdminId = admin.Id,
                    CreatedAt = DateTime.UtcNow
                });

                var studentIds = await _userManager.GetUsersInRoleAsync("Student");
                foreach (var student in studentIds)
                {
                    _db.Notifications.Add(new NotificationItem
                    {
                        UserId = student.Id,
                        Title = "New announcement",
                        Message = model.Title,
                        Type = "Info",
                        CreatedAt = DateTime.UtcNow
                    });
                }
            }

            await _db.SaveChangesAsync();
            TempData["SuccessMessage"] = "Announcement saved.";
            return RedirectToAction(nameof(Announcements));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAnnouncement(int id)
        {
            var announcement = await _db.Announcements.FindAsync(id);
            if (announcement != null)
            {
                _db.Announcements.Remove(announcement);
                await _db.SaveChangesAsync();
            }

            TempData["SuccessMessage"] = "Announcement deleted.";
            return RedirectToAction(nameof(Announcements));
        }

        [HttpGet]
        public async Task<IActionResult> Reports(string reportType = "Sessions")
        {
            var model = await BuildReportsViewModelAsync(reportType, DateTime.Today.AddDays(-30), DateTime.Today, null);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reports(ReportsViewModel model)
        {
            var refreshed = await BuildReportsViewModelAsync(model.ReportType, model.StartDate, model.EndDate, model.SearchTerm);
            return View(refreshed);
        }

        [HttpGet]
        public async Task<IActionResult> Export(string reportType, string format, DateTime startDate, DateTime endDate, string? searchTerm)
        {
            var model = await BuildReportsViewModelAsync(reportType, startDate, endDate, searchTerm);
            var fileRows = model.Rows.Any()
                ? model.Rows
                : new List<string[]> { new[] { "No data found for the selected report." } };

            var fileName = $"{reportType.ToLower()}-report-{DateTime.Today:yyyyMMdd}";
            return format.ToLower() switch
            {
                "csv" => File(_reportExportService.BuildCsv(fileRows), "text/csv", $"{fileName}.csv"),
                "docx" => File(_reportExportService.BuildDocx($"{reportType} Report", fileRows), "application/vnd.openxmlformats-officedocument.wordprocessingml.document", $"{fileName}.docx"),
                "pdf" => File(_reportExportService.BuildPdf($"{reportType} Report", fileRows), "application/pdf", $"{fileName}.pdf"),
                _ => RedirectToAction(nameof(Reports))
            };
        }

        private IQueryable<StudentListItemViewModel> BuildStudentDirectoryQuery()
        {
            return _db.Students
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
                    Points = user.RewardPoints > 0 ? user.RewardPoints : user.Points,
                    HasActiveSession = _db.SitInSessions.Any(session => session.StudentId == user.Id && session.Status == "Active")
                });
        }

        private async Task AddNotificationAsync(string userId, string title, string message, string type)
        {
            _db.Notifications.Add(new NotificationItem
            {
                UserId = userId,
                Title = title,
                Message = message,
                Type = type,
                CreatedAt = DateTime.UtcNow
            });

            await Task.CompletedTask;
        }

        private static void NormalizeStudentSessionState(ApplicationUser student)
        {
            if (student.TotalSessions <= 0)
            {
                student.TotalSessions = Math.Max(
                    ApplicationUser.DefaultSessionAllocation,
                    student.RemainingSessions + student.TotalSessionsUsed);
            }

            if (student.RewardPoints < student.Points)
            {
                student.RewardPoints = student.Points;
            }

            if (student.Points < student.RewardPoints)
            {
                student.Points = student.RewardPoints;
            }

            if (student.RemainingSessions < 0)
            {
                student.RemainingSessions = 0;
            }
        }

        private async Task<ReportsViewModel> BuildReportsViewModelAsync(string reportType, DateTime startDate, DateTime endDate, string? searchTerm)
        {
            var normalizedStart = startDate.Date;
            var normalizedEnd = endDate.Date.AddDays(1).AddTicks(-1);
            var model = new ReportsViewModel
            {
                ReportType = reportType,
                StartDate = startDate.Date,
                EndDate = endDate.Date,
                SearchTerm = searchTerm
            };

            if (reportType == "Reservations")
            {
                var query = _db.Reservations.Include(item => item.Student).AsQueryable();
                query = query.Where(item => item.ReservationDate >= normalizedStart && item.ReservationDate <= normalizedEnd);
                if (!string.IsNullOrWhiteSpace(searchTerm))
                {
                    query = query.Where(item => item.Student!.IdNumber.Contains(searchTerm) || item.Student!.FirstName.Contains(searchTerm) || item.Student!.LastName.Contains(searchTerm));
                }

                model.Reservations = await query.OrderByDescending(item => item.ReservationDate).ToListAsync();
                model.Rows = model.Reservations
                    .Select(item => new[]
                    {
                        item.Student?.IdNumber ?? string.Empty,
                        item.Student?.FullName ?? string.Empty,
                        item.LabName,
                        item.ReservationDate.ToString("yyyy-MM-dd"),
                        $"{item.StartTime:hh\\:mm} - {item.EndTime:hh\\:mm}",
                        item.Status
                    })
                    .ToList();
            }
            else if (reportType == "Rewards")
            {
                var query = _db.RewardPoints.Include(item => item.Student).AsQueryable();
                query = query.Where(item => item.AwardedAt >= normalizedStart && item.AwardedAt <= normalizedEnd);
                if (!string.IsNullOrWhiteSpace(searchTerm))
                {
                    query = query.Where(item => item.Student!.IdNumber.Contains(searchTerm) || item.Student!.FirstName.Contains(searchTerm) || item.Student!.LastName.Contains(searchTerm));
                }

                model.Rewards = await query.OrderByDescending(item => item.AwardedAt).ToListAsync();
                model.Rows = model.Rewards
                    .Select(item => new[]
                    {
                        item.Student?.IdNumber ?? string.Empty,
                        item.Student?.FullName ?? string.Empty,
                        item.Points.ToString(),
                        item.Source,
                        item.AwardedAt.ToString("yyyy-MM-dd HH:mm"),
                        item.IsManual ? "Manual" : "Automatic"
                    })
                    .ToList();
            }
            else
            {
                var query = _db.SitInSessions.Include(item => item.Student).AsQueryable();
                query = query.Where(item => item.TimeIn >= normalizedStart && item.TimeIn <= normalizedEnd);
                if (!string.IsNullOrWhiteSpace(searchTerm))
                {
                    query = query.Where(item => item.Student!.IdNumber.Contains(searchTerm) || item.Student!.FirstName.Contains(searchTerm) || item.Student!.LastName.Contains(searchTerm));
                }

                var sessions = await query.ToListAsync();
                model.Sessions = sessions.OrderByDescending(item => item.TimeIn).ToList();

                model.Rows = model.Sessions
                    .Select(item => new[]
                    {
                        item.Student?.IdNumber ?? string.Empty,
                        item.Student?.FullName ?? string.Empty,
                        item.LabName,
                        item.Purpose,
                        item.TimeIn.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
                        item.TimeOut?.ToLocalTime().ToString("yyyy-MM-dd HH:mm") ?? "Active",
                        item.Status
                    })
                    .ToList();
            }

            return model;
        }

        private async Task<List<DashboardCardViewModel>> BuildDashboardStatsAsync()
        {
            var today = DateTime.Today;
            var totalStudents = await _db.Students.CountAsync();
            var activeUsers = await _db.SitInSessions.CountAsync(item => item.Status == "Active");
            var totalSessions = await _db.SitInSessions.CountAsync();
            var pendingReservations = await _db.Reservations.CountAsync(item => item.Status == "Pending");
            var todaysReservations = await _db.Reservations.CountAsync(item => item.ReservationDate == today);

            return new List<DashboardCardViewModel>
            {
                new()
                {
                    Title = "Total Students",
                    Value = totalStudents.ToString(),
                    Subtitle = "Registered student accounts",
                    AccentClass = "accent-sky"
                },
                new()
                {
                    Title = "Active Sit-Ins",
                    Value = activeUsers.ToString(),
                    Subtitle = "Students currently inside the lab",
                    AccentClass = "accent-emerald"
                },
                new()
                {
                    Title = "Total Sit-Ins",
                    Value = totalSessions.ToString(),
                    Subtitle = "All recorded sessions",
                    AccentClass = "accent-rose"
                },
                new()
                {
                    Title = "Pending Reservations",
                    Value = pendingReservations.ToString(),
                    Subtitle = $"{todaysReservations} scheduled for today",
                    AccentClass = "accent-amber"
                }
            };
        }

        private async Task<DashboardAnalyticsViewModel> BuildDashboardAnalyticsAsync()
        {
            var today = DateTime.Today;
            var dateRange = Enumerable.Range(0, 7)
                .Select(offset => today.AddDays(offset - 6))
                .ToList();

            var sessionTimes = await _db.SitInSessions
                .Where(item => item.TimeIn >= dateRange.First())
                .Select(item => item.TimeIn)
                .ToListAsync();

            var reservationDates = await _db.Reservations
                .Where(item => item.ReservationDate >= dateRange.First())
                .Select(item => item.ReservationDate)
                .ToListAsync();

            var rewardDates = await _db.RewardPoints
                .Where(item => item.AwardedAt >= dateRange.First())
                .Select(item => item.AwardedAt)
                .ToListAsync();

            var labUsage = await _db.SitInSessions
                .GroupBy(item => item.LabName)
                .Select(group => new
                {
                    Label = string.IsNullOrWhiteSpace(group.Key) ? "Unassigned Lab" : group.Key,
                    Count = group.Count()
                })
                .OrderByDescending(item => item.Count)
                .Take(6)
                .ToListAsync();

            var reservationStatus = await _db.Reservations
                .GroupBy(item => item.Status)
                .Select(group => new
                {
                    Label = string.IsNullOrWhiteSpace(group.Key) ? "Unknown" : group.Key,
                    Count = group.Count()
                })
                .OrderByDescending(item => item.Count)
                .ToListAsync();
            
             var langUsage = await _db.SitInSessions
                .GroupBy(s => s.LanguageUsed)
                .Select(group => new 
                { 
                    Language = group.Key ?? "Unknown", 
                    Count = group.Count() 
                })
                .OrderByDescending(x => x.Count)
                .ToListAsync();

            return new DashboardAnalyticsViewModel
            {
                UpdatedAt = DateTime.Now,
                TrendLabels = dateRange.Select(item => item.ToString("MMM dd")).ToList(),
                SessionsTrend = dateRange.Select(day => sessionTimes.Count(item => item.Date == day)).ToList(),
                ReservationsTrend = dateRange.Select(day => reservationDates.Count(item => item.Date == day)).ToList(),
                RewardsTrend = dateRange.Select(day => rewardDates.Count(item => item.Date == day)).ToList(),
                LabLabels = labUsage.Select(item => item.Label).ToList(),
                LabCounts = labUsage.Select(item => item.Count).ToList(),
                ReservationStatusLabels = reservationStatus.Select(item => item.Label).ToList(),
                ReservationStatusCounts = reservationStatus.Select(item => item.Count).ToList(),
                LanguageLabels = langUsage.Select(x => x.Language).ToList(),
                LanguageCounts = langUsage.Select(x => x.Count).ToList(),
                MostUsedLanguage = langUsage.FirstOrDefault()?.Language ?? "None"
            };
        }
    }
}
