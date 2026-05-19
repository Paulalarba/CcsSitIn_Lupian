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
        private const int PointsRequiredForExtraSession = 3;
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ReportExportService _reportExportService;
        private readonly LiveUpdateNotifier _liveUpdates;

        public AdminController(
            ApplicationDbContext db,
            UserManager<ApplicationUser> userManager,
            ReportExportService reportExportService,
            LiveUpdateNotifier liveUpdates)
        {
            _db = db;
            _userManager = userManager;
            _reportExportService = reportExportService;
            _liveUpdates = liveUpdates;
        }

        [HttpGet]
        public async Task<IActionResult> Reports(DateTime? startDate = null, DateTime? endDate = null, string? labFilter = null)
        {
            var start = startDate ?? DateTime.Today.AddDays(-30);
            var end = endDate ?? DateTime.Today;

            var model = await BuildReportsViewModelAsync(start, end, labFilter);
            return View(model);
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
                AnnouncementForm = new AnnouncementFormViewModel(),
                // Defer heavy analytics and stats to AJAX to improve initial page load speed
                Analytics = new DashboardAnalyticsViewModel(),
                Stats = new List<DashboardCardViewModel>()
            };

            return View(viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> DashboardAnalytics()
        {
            // Note: These are now called via AJAX immediately after page load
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
        public async Task<IActionResult> GetStats()
        {
            var stats = await BuildDashboardStatsAsync();

            return Json(new
            {
                totalStudents = stats.FirstOrDefault(item => item.Title == "Total Students")?.Value ?? "0",
                currentlySitIn = stats.FirstOrDefault(item => item.Title == "Active Sit-Ins")?.Value ?? "0",
                totalSitIn = stats.FirstOrDefault(item => item.Title == "Total Sit-Ins")?.Value ?? "0",
                pendingReservations = stats.FirstOrDefault(item => item.Title == "Pending Reservations")?.Value ?? "0"
            });
        }

        [HttpGet]
        public async Task<IActionResult> GetAnalytics()
        {
            var analytics = await BuildDashboardAnalyticsAsync();
            return Json(analytics.LanguageLabels.Select((label, index) => new
            {
                language = label,
                count = analytics.LanguageCounts.ElementAtOrDefault(index)
            }));
        }

        [HttpGet]
        public async Task<IActionResult> GetActiveSessions()
        {
            var sessions = await _db.SitInSessions
                .Include(item => item.Student)
                .Where(item => item.Status == "Active")
                .OrderByDescending(item => item.TimeIn)
                .Select(item => new
                {
                    item.Id,
                    idNumber = item.Student!.IdNumber,
                    fullName = item.Student!.FullName,
                    lab = item.LabName,
                    timeIn = item.TimeIn.ToLocalTime().ToString("MMM dd, hh:mm tt")
                })
                .ToListAsync();

            return Json(sessions);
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
        // 1. GET: Admin/EditStudent/id
        [HttpGet]
        public async Task<IActionResult> EditStudent(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }

            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            // Map the ApplicationUser data to the EditStudentViewModel
            var viewModel = new EditStudentViewModel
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

            return View(viewModel);
        }

        // 2. POST: Admin/EditStudent
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditStudent(EditStudentViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByIdAsync(model.Id);
            if (user == null)
            {
                return NotFound();
            }

            // Update user properties from the form
            user.FirstName = model.FirstName;
            user.MiddleName = model.MiddleName;
            user.LastName = model.LastName;
            user.Course = model.Course;
            user.YearLevel = model.YearLevel;
            user.Address = model.Address;
            user.RemainingSessions = model.RemainingSessions;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                return View(model);
            }

            await _liveUpdates.AdminDataChangedAsync("student-updated");
            await _liveUpdates.StudentDataChangedAsync(user.Id, "profile-updated");

            TempData["SuccessMessage"] = "Student profile updated successfully.";
            return RedirectToAction(nameof(Students));
        }

        [HttpGet]
        public async Task<IActionResult> SearchStudents(string? search)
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

            var users = await query
                .OrderBy(item => item.FullName)
                .Take(100)
                .ToListAsync();

            var userIds = users.Select(item => item.UserId).ToList();
            var pictures = await _userManager.Users
                .Where(item => userIds.Contains(item.Id))
                .Select(item => new { item.Id, item.ProfilePicture })
                .ToDictionaryAsync(item => item.Id, item => item.ProfilePicture);

            return Json(users.Select(item => new
            {
                id = item.UserId,
                userId = item.UserId,
                item.IdNumber,
                item.FullName,
                item.Course,
                item.YearLevel,
                item.RemainingSessions,
                item.Points,
                profilePicture = pictures.GetValueOrDefault(item.UserId)
            }));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteStudent(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            var hasActiveSession = await _db.SitInSessions.AnyAsync(item => item.StudentId == id && item.Status == "Active");
            if (hasActiveSession)
            {
                TempData["ErrorMessage"] = "End the student's active sit-in session before deleting the account.";
                return RedirectToAction(nameof(Students));
            }

            var result = await _userManager.DeleteAsync(user);
            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] = string.Join(" ", result.Errors.Select(item => item.Description));
                return RedirectToAction(nameof(Students));
            }

            await _liveUpdates.AdminDataChangedAsync("student-deleted");
            TempData["SuccessMessage"] = "Student account deleted.";
            return RedirectToAction(nameof(Students));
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
                var resId         = reservation.Id;
                var resLabName    = reservation.LabName;
                var resSeatNumber = reservation.SeatNumber;
                var resStartTime  = reservation.StartTime;
                var resEndTime    = reservation.EndTime;
                var dateStart     = reservation.ReservationDate.Date;
                var dateEnd       = dateStart.AddDays(1);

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
            await _liveUpdates.AdminDataChangedAsync("reservation-reviewed");
            await _liveUpdates.StudentDataChangedAsync(reservation.StudentId, "reservation-reviewed");

            TempData["SuccessMessage"] = $"Reservation {reservation.Status.ToLower()} successfully.";
            return RedirectToAction(nameof(Reservations));
        }

        [HttpGet]
        public async Task<IActionResult> SitIn()
        {
            var model = new SitInViewModel();

            // FIX: Populate the tables immediately on page load
            await PopulateSessionData(model);

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> LookupStudent(string idNumber)
        {
            if (string.IsNullOrWhiteSpace(idNumber)) return Json(new { found = false });
            var student = await _userManager.Users.FirstOrDefaultAsync(item => item.IdNumber == idNumber.Trim());
            if (student == null) return Json(new { found = false });
            NormalizeStudentSessionState(student);
            return Json(new { found = true, studentId = student.Id, fullName = student.FullName, course = student.Course, yearLevel = student.YearLevel, remainingSessions = student.RemainingSessions });
        }

        [HttpGet]
        public async Task<IActionResult> GetLabOccupancy(string labName)
        {
            if (string.IsNullOrWhiteSpace(labName)) return Json(new { occupied = new List<object>() });

            var activeSessions = await _db.SitInSessions
                .Include(s => s.Student)
                .Where(s => s.LabName == labName && s.Status == "Active")
                .Select(s => new
                {
                    seatNumber = (string?)s.SeatNumber,
                    studentName = s.Student != null ? s.Student.FullName : "Unknown",
                    type = "SitIn"
                })
                .ToListAsync();

            var today = DateTime.SpecifyKind(DateTime.Today, DateTimeKind.Utc);
            var currentTime = DateTime.Now.TimeOfDay;

            var activeReservations = await _db.Reservations
                .Include(r => r.Student)
                .Where(r => r.LabName == labName && 
                            r.ReservationDate == today && 
                            r.Status == "Approved" &&
                            r.StartTime <= currentTime && r.EndTime >= currentTime)
                .Select(r => new
                {
                    seatNumber = (string?)r.SeatNumber,
                    studentName = r.Student != null ? r.Student.FullName : "Unknown",
                    type = "Reservation"
                })
                .ToListAsync();

            var disabledPCs = await _db.LabPCs
                .Where(p => p.LabName == labName && !p.IsAvailable)
                .Select(p => new
                {
                    seatNumber = (string?)p.PCNumber,
                    studentName = "Unavailable",
                    type = "Disabled"
                })
                .ToListAsync();

            return Json(new { 
                occupied = activeSessions.Concat(activeReservations).Concat(disabledPCs).ToList() 
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdatePCStatus([FromBody] PCStatusUpdateModel model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.LabName) || model.PCNumbers == null || !model.PCNumbers.Any())
            {
                return Json(new { success = false, message = "Invalid data." });
            }

            foreach (var pcNumber in model.PCNumbers)
            {
                var pc = await _db.LabPCs.FirstOrDefaultAsync(p => p.LabName == model.LabName && p.PCNumber == pcNumber);
                if (pc == null)
                {
                    pc = new LabPC { LabName = model.LabName, PCNumber = pcNumber, IsAvailable = model.IsAvailable };
                    _db.LabPCs.Add(pc);
                }
                else
                {
                    pc.IsAvailable = model.IsAvailable;
                }
            }

            await _db.SaveChangesAsync();
            await _liveUpdates.AdminDataChangedAsync("pc-status-updated");
            // Also notify all students as this affects reservation availability
            await _liveUpdates.AnnouncementChangedAsync("All"); 

            return Json(new { success = true });
        }

        public class PCStatusUpdateModel
        {
            public string LabName { get; set; } = string.Empty;
            public List<string> PCNumbers { get; set; } = new();
            public bool IsAvailable { get; set; }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SitIn(SitInViewModel model)
        {
            // 1. Validation check
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Please complete all required fields.";
                await PopulateSessionData(model);
                return View(model);
            }

            // 2. Student existence check
            var student = await _userManager.Users
                .FirstOrDefaultAsync(item => item.IdNumber == model.IdNumber.Trim());

            if (student == null)
            {
                TempData["ErrorMessage"] = "No student was found with the supplied ID number.";
                await PopulateSessionData(model);
                return View(model);
            }

            // 3. Success -> Hand off to session creation
            return await StartSession(new SessionActionViewModel
            {
                StudentId = student.Id,
                LabName = model.Lab,
                SeatNumber = model.SeatNumber,
                Purpose = "Sit-in session",
                LanguageUsed = model.LanguageUsed
            });
        }

        // HELPER METHOD: This ensures the right-hand tables (Active/Past) 
        // are always loaded when returning to the SitIn view.
        private async Task PopulateSessionData(SitInViewModel model)
        {
            model.ActiveSessions = await _db.SitInSessions
                .Include(s => s.Student)
                .Where(s => s.Status == "Active")
                .OrderByDescending(s => s.TimeIn)
                .ToListAsync();

            model.PastSessions = await _db.SitInSessions
                .Include(s => s.Student)
                .Where(s => s.Status == "Completed")
                .OrderByDescending(s => s.TimeIn)
                .Take(10) // Limit to recent 10 for performance
                .ToListAsync();
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StartSession(SessionActionViewModel model)
        {
            var student = await _userManager.FindByIdAsync(model.StudentId);
            var admin = await _userManager.GetUserAsync(User);

            if (student == null || admin == null) return NotFound();

            NormalizeStudentSessionState(student);

            if (student.RemainingSessions <= 0)
            {
                TempData["ErrorMessage"] = "The selected student has no remaining sit-in sessions.";
                return RedirectToAction(nameof(SitIn));
            }

            var hasActiveSession = await _db.SitInSessions.AnyAsync(item => item.StudentId == student.Id && item.Status == "Active");
            if (hasActiveSession)
            {
                TempData["ErrorMessage"] = "That student already has an active sit-in session.";
                return RedirectToAction(nameof(SitIn));
            }

            var isSeatOccupied = await _db.SitInSessions.AnyAsync(s => s.LabName == model.LabName && s.SeatNumber == model.SeatNumber && s.Status == "Active");
            if (isSeatOccupied)
            {
                TempData["ErrorMessage"] = "The selected seat is already occupied by another student.";
                return RedirectToAction(nameof(SitIn));
            }

            var isPCDisabled = await _db.LabPCs.AnyAsync(p => p.LabName == model.LabName && p.PCNumber == model.SeatNumber && !p.IsAvailable);
            if (isPCDisabled)
            {
                TempData["ErrorMessage"] = $"PC #{model.SeatNumber} is currently unavailable/disabled.";
                return RedirectToAction(nameof(SitIn));
            }

            var session = new SitInSession
            {
                StudentId = student.Id,
                LabName = model.LabName,
                SeatNumber = model.SeatNumber,
                Purpose = model.Purpose,
                LanguageUsed = model.LanguageUsed,
                Status = "Active",
                TimeIn = DateTime.UtcNow,
                ApprovedAt = DateTime.UtcNow,
                ApprovedByAdminId = admin.Id
            };

            student.RemainingSessions -= 1;
            student.TotalSessionsUsed += 1;
            _db.SitInSessions.Add(session);
            await _db.SaveChangesAsync();

            await AddNotificationAsync(student.Id, "Sit-in started", $"Your session in {model.LabName} has been started.", "Info");
            await _db.SaveChangesAsync();
            await _liveUpdates.AdminDataChangedAsync("session-started");
            await _liveUpdates.StudentDataChangedAsync(student.Id, "session-started");

            TempData["SuccessMessage"] = "Sit-in session started successfully.";
            return RedirectToAction(nameof(SitIn));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EndSession(int id)
        {
            var session = await _db.SitInSessions.Include(item => item.Student).FirstOrDefaultAsync(item => item.Id == id);
            if (session == null) return NotFound();

            session.TimeOut = DateTime.UtcNow;
            session.Status = "Completed";

            await _db.SaveChangesAsync();
            await _liveUpdates.AdminDataChangedAsync("session-ended");
            await _liveUpdates.StudentDataChangedAsync(session.StudentId, "session-ended");

            TempData["SuccessMessage"] = "Session ended.";
            return RedirectToAction(nameof(SitIn));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> TimeOut(int id)
        {
            return EndSession(id);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitFeedback(FeedbackInputViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Feedback submission is incomplete.";
                return RedirectToAction(nameof(SitIn));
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
            await _liveUpdates.StudentDataChangedAsync(session.StudentId, "feedback-added");

            TempData["SuccessMessage"] = "Feedback saved successfully.";
            return RedirectToAction(nameof(SitIn));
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

                session.PointsAwarded = model.PointsAwarded;
                student.RewardPoints += model.PointsAwarded;
                // Points is used for Total (Leaderboard), while RewardPoints is the accumulator/balance
                student.Points += model.PointsAwarded;

                int additionalSessions = 0;
                string rewardNote = "Reward point(s) earned.";

                if (student.RewardPoints >= PointsRequiredForExtraSession)
                {
                    additionalSessions = student.RewardPoints / PointsRequiredForExtraSession;
                    student.TotalSessions += additionalSessions;
                    student.RemainingSessions += additionalSessions;
                    student.RewardPoints %= PointsRequiredForExtraSession;
                    rewardNote = $"Earned {additionalSessions} additional session(s) after reaching {PointsRequiredForExtraSession} points.";
                }

                _db.RewardPoints.Add(new RewardPoint
                {
                    StudentId = student.Id,
                    SitInSessionId = session.Id,
                    Points = model.PointsAwarded,
                    Source = "No violation",
                    Notes = rewardNote,
                    IsManual = true,
                    AwardedByAdminId = admin.Id,
                    AwardedAt = DateTime.UtcNow
                });

                string notificationMsg = additionalSessions > 0 
                    ? $"{model.PointsAwarded} point(s) awarded. You've reached {PointsRequiredForExtraSession} points and earned {additionalSessions} extra session(s)!"
                    : $"{model.PointsAwarded} point(s) awarded for your clean sit-in session.";

                await AddNotificationAsync(
                    student.Id,
                    "Reward points awarded",
                    notificationMsg,
                    "Success");
            }

            await _db.SaveChangesAsync();
            await _liveUpdates.AdminDataChangedAsync("reward-evaluated");
            await _liveUpdates.StudentDataChangedAsync(student.Id, "reward-evaluated");

            TempData["SuccessMessage"] = model.HasViolation
                ? "Session evaluated with violations. No points were awarded."
                : "Reward point(s) granted successfully.";
            return RedirectToAction("SitIn");
        }

        [HttpGet]
        public async Task<IActionResult> Records(string? search, string? lab, string? date, int page = 1)
        {
            const int pageSize = 10;
            var query = _db.SitInSessions.Include(item => item.Student).AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(item =>
                    item.Student!.IdNumber.ToLower().Contains(term) ||
                    item.Student!.FirstName.ToLower().Contains(term) ||
                    item.Student!.LastName.ToLower().Contains(term));
            }

            if (!string.IsNullOrWhiteSpace(lab))
            {
                query = query.Where(item => item.LabName == lab);
            }

            if (DateTime.TryParse(date, out var parsedDate))
            {
                var start = parsedDate.Date;
                var end = start.AddDays(1);
                query = query.Where(item => item.TimeIn >= start && item.TimeIn < end);
            }

            var totalRecords = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalRecords / (double)pageSize));
            page = Math.Clamp(page, 1, totalPages);

            var sessions = await query
                .OrderByDescending(item => item.TimeIn)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.Page = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalRecords = totalRecords;
            ViewBag.Search = search;
            ViewBag.Lab = lab;
            ViewBag.Date = date;

            var records = sessions.Select(ToSitInRecord).ToList();
            return View(records);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteRecord(int id)
        {
            var session = await _db.SitInSessions.FindAsync(id);
            if (session == null)
            {
                return NotFound();
            }

            _db.SitInSessions.Remove(session);
            await _db.SaveChangesAsync();
            await _liveUpdates.AdminDataChangedAsync("record-deleted");
            await _liveUpdates.StudentDataChangedAsync(session.StudentId, "record-deleted");

            TempData["RecordSuccess"] = "Sit-in record deleted.";
            return RedirectToAction(nameof(Records));
        }

        [HttpGet]
        public async Task<IActionResult> ExportCsv(string? lab, string? date)
        {
            var query = _db.SitInSessions.Include(item => item.Student).AsQueryable();

            if (!string.IsNullOrWhiteSpace(lab))
            {
                query = query.Where(item => item.LabName == lab);
            }

            if (DateTime.TryParse(date, out var parsedDate))
            {
                var start = parsedDate.Date;
                var end = start.AddDays(1);
                query = query.Where(item => item.TimeIn >= start && item.TimeIn < end);
            }

            var rows = await query
                .OrderByDescending(item => item.TimeIn)
                .Select(item => new[]
                {
                    item.Student!.IdNumber,
                    item.Student!.FullName,
                    item.LabName,
                    item.Purpose,
                    item.TimeIn.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
                    item.TimeOut.HasValue ? item.TimeOut.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm") : "Active",
                    item.Status
                })
                .ToListAsync();

            rows.Insert(0, new[] { "Student ID", "Name", "Lab", "Purpose", "Time In", "Time Out", "Status" });
            return File(_reportExportService.BuildCsv(rows), "text/csv", $"sit-in-records-{DateTime.Today:yyyyMMdd}.csv");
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
                existing.Audience = "All";
                existing.UpdatedAt = DateTime.UtcNow;
            }
            else
            {
                _db.Announcements.Add(new Announcement
                {
                    Title = model.Title,
                    Content = model.Content,
                    Audience = "All",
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
            await _liveUpdates.AdminDataChangedAsync("announcement-saved");
            await _liveUpdates.AnnouncementChangedAsync("All");
            TempData["SuccessMessage"] = "Announcement saved.";
            return RedirectToAction(nameof(Announcements));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAnnouncement(int id)
        {
            var announcement = await _db.Announcements.FindAsync(id);
            if (announcement == null)
            {
                return NotFound();
            }

            var audience = announcement.Audience;
            _db.Announcements.Remove(announcement);
            await _db.SaveChangesAsync();

            await _liveUpdates.AdminDataChangedAsync("announcement-deleted");
            await _liveUpdates.AnnouncementChangedAsync(audience);

            TempData["SuccessMessage"] = "Announcement deleted successfully.";
            return RedirectToAction(nameof(Announcements));
        }

        // FIXED: This was the "orphaned" code block. I've wrapped it in a proper method.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetSessions()
        {
            var students = await _userManager.GetUsersInRoleAsync("Student");
            foreach (var student in students)
            {
                student.RemainingSessions = ApplicationUser.DefaultSessionAllocation;
                await _userManager.UpdateAsync(student);
            }

            await _liveUpdates.AdminDataChangedAsync("sessions-reset");
            TempData["SuccessMessage"] = "All student sessions have been reset.";
            return RedirectToAction(nameof(Students));
        }

        [HttpGet]
        public async Task<IActionResult> ExportReport(string format, DateTime startDate, DateTime endDate, string? labFilter)
        {
            var model = await BuildReportsViewModelAsync(startDate, endDate, labFilter);
            
            // Define comprehensive headers for "all data by column"
            var headers = new[] { "Student ID", "Full Name", "Lab", "Purpose", "Time In", "Time Out", "Duration (Min)", "Status", "Violation", "Violation Remarks", "Points Awarded" };
            
            var fileRows = new List<string[]> { headers };
            
            foreach (var s in model.Sessions)
            {
                var duration = s.TimeOut.HasValue ? (s.TimeOut.Value - s.TimeIn).TotalMinutes.ToString("F1") : "N/A";
                fileRows.Add(new[]
                {
                    s.Student?.IdNumber ?? string.Empty,
                    s.Student?.FullName ?? string.Empty,
                    s.LabName,
                    s.Purpose,
                    s.TimeIn.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
                    s.TimeOut?.ToLocalTime().ToString("yyyy-MM-dd HH:mm") ?? "Active",
                    duration,
                    s.Status,
                    s.HasViolation ? "Yes" : "No",
                    s.ViolationRemarks ?? string.Empty,
                    s.PointsAwarded.ToString()
                });
            }

            if (fileRows.Count == 1) // Only headers
            {
                fileRows.Add(new[] { "No data found for the selected filters.", "", "", "", "", "", "", "", "", "", "" });
            }

            var fileName = $"sitin-report-{DateTime.Today:yyyyMMdd}";
            return format.ToLower() switch
            {
                "csv" => File(_reportExportService.BuildCsv(fileRows), "text/csv", $"{fileName}.csv"),
                "docx" => File(_reportExportService.BuildDocx("CCS SitIn Report", fileRows), "application/vnd.openxmlformats-officedocument.wordprocessingml.document", $"{fileName}.docx"),
                "pdf" => File(_reportExportService.BuildPdf("CCS SitIn Report", fileRows), "application/pdf", $"{fileName}.pdf"),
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
                    Points = user.Points, // Use total points for leaderboard/display
                    HasActiveSession = _db.SitInSessions.Any(session => session.StudentId == user.Id && session.Status == "Active")
                });
        }

        private async Task AddNotificationAsync(string userId, string title, string message, string type)
        {
            _db.Notifications.Add(new NotificationItem { UserId = userId, Title = title, Message = message, Type = type, CreatedAt = DateTime.UtcNow });
            await Task.CompletedTask;
        }

        private static SitInRecord ToSitInRecord(SitInSession session)
        {
            return new SitInRecord
            {
                Id = session.Id,
                UserId = session.StudentId,
                User = session.Student,
                Lab = session.LabName,
                Purpose = session.Purpose,
                TimeIn = session.TimeIn.ToLocalTime(),
                TimeOut = session.TimeOut?.ToLocalTime(),
                Status = session.Status == "Active" ? "Ongoing" : "Done",
                IsEvaluated = session.IsRewardEvaluated,
                HasViolation = session.HasViolation,
                ViolationDetails = session.ViolationRemarks,
                PointsAwarded = session.PointsAwarded
            };
        }

        private static void NormalizeStudentSessionState(ApplicationUser student)
        {
            if (student.TotalSessions <= 0) student.TotalSessions = ApplicationUser.DefaultSessionAllocation;
            if (student.RemainingSessions < 0) student.RemainingSessions = 0;
            if (student.RewardPoints < 0) student.RewardPoints = 0;
            if (student.Points < 0) student.Points = 0;
        }

        private async Task<ReportsViewModel> BuildReportsViewModelAsync(DateTime startDate, DateTime endDate, string? labFilter)
        {
            var normalizedStart = DateTime.SpecifyKind(startDate.Date, DateTimeKind.Utc);
            var normalizedEnd = DateTime.SpecifyKind(endDate.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc);
            var model = new ReportsViewModel
            {
                StartDate = startDate.Date,
                EndDate = endDate.Date,
                LabFilter = labFilter,
                AvailableLabs = await _db.LabPCs.Select(p => p.LabName).Distinct().ToListAsync()
            };

            // Ensure specific labs are always available for selection
            var requiredLabs = new[] { "lab502", "lab504", "lab506", "maclab" };
            foreach (var lab in requiredLabs)
            {
                if (!model.AvailableLabs.Contains(lab))
                {
                    model.AvailableLabs.Add(lab);
                }
            }
            model.AvailableLabs = model.AvailableLabs.OrderBy(l => l).ToList();

            var query = _db.SitInSessions.Include(item => item.Student).AsQueryable();
            query = query.Where(item => item.TimeIn >= normalizedStart && item.TimeIn <= normalizedEnd);
            
            if (!string.IsNullOrWhiteSpace(labFilter))
            {
                query = query.Where(item => item.LabName == labFilter);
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

            return model;
        }

        private async Task<List<DashboardCardViewModel>> BuildDashboardStatsAsync()
        {
            var today = DateTime.SpecifyKind(DateTime.Today, DateTimeKind.Utc);
            
            // Using separate tasks to potentially allow EF to pipeline or at least structure cleanly
            // Note: Parallel execution on same context is not allowed, so these still run sequentially but are cleanly separated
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
            var today = DateTime.SpecifyKind(DateTime.Today, DateTimeKind.Utc);
            var startDate = today.AddDays(-6);
            var dateRange = Enumerable.Range(0, 7)
                .Select(offset => startDate.AddDays(offset))
                .ToList();

            // SESSIONS TREND - Optimized with DB-side grouping
            var sessionTrendData = await _db.SitInSessions
                .Where(item => item.TimeIn >= startDate)
                .GroupBy(item => item.TimeIn.Date)
                .Select(g => new { Date = g.Key, Count = g.Count() })
                .ToListAsync();

            // RESERVATIONS TREND
            var reservationTrendData = await _db.Reservations
                .Where(item => item.ReservationDate >= startDate)
                .GroupBy(item => item.ReservationDate)
                .Select(g => new { Date = g.Key, Count = g.Count() })
                .ToListAsync();

            // REWARDS TREND
            var rewardTrendData = await _db.RewardPoints
                .Where(item => item.AwardedAt >= startDate)
                .GroupBy(item => item.AwardedAt.Date)
                .Select(g => new { Date = g.Key, Count = g.Count() })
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
                SessionsTrend = dateRange.Select(day => sessionTrendData.FirstOrDefault(x => x.Date == day)?.Count ?? 0).ToList(),
                ReservationsTrend = dateRange.Select(day => reservationTrendData.FirstOrDefault(x => x.Date == day)?.Count ?? 0).ToList(),
                RewardsTrend = dateRange.Select(day => rewardTrendData.FirstOrDefault(x => x.Date == day)?.Count ?? 0).ToList(),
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
