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
    [Authorize(Roles = "Student")]
    public class StudentController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ApplicationDbContext _db;
        private readonly IWebHostEnvironment _environment;
        private readonly LiveUpdateNotifier _liveUpdates;

        public StudentController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ApplicationDbContext db,
            IWebHostEnvironment environment,
            LiveUpdateNotifier liveUpdates)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _db = db;
            _environment = environment;
            _liveUpdates = liveUpdates;
        }

        // =================================================================================
        // MAIN DASHBOARD & NAVIGATION
        // =================================================================================

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var student = await _userManager.GetUserAsync(User);
            if (student == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var viewModel = new StudentDashboardViewModel
            {
                Student = student,
                Announcements = await _db.Announcements
                    .OrderByDescending(item => item.CreatedAt)
                    .Take(6)
                    .ToListAsync(),
                LabRules = await _db.LabRules
                    .OrderBy(item => item.DisplayOrder)
                    .ToListAsync(),
                Reservations = await _db.Reservations
                    .Where(item => item.StudentId == student.Id)
                    .OrderByDescending(item => item.CreatedAt)
                    .ToListAsync(),
                SessionHistory = await _db.SitInSessions
                    .Where(item => item.StudentId == student.Id)
                    .OrderByDescending(item => item.TimeIn)
                    .ToListAsync(),
                Feedback = await _db.Feedback
                    .Where(item => item.StudentId == student.Id)
                    .Include(item => item.SitInSession)
                    .OrderByDescending(item => item.CreatedAt)
                    .ToListAsync(),
                RewardTimeline = await _db.RewardPoints
                    .Where(item => item.StudentId == student.Id)
                    .OrderByDescending(item => item.AwardedAt)
                    .ToListAsync(),
                Notifications = await _db.Notifications
                    .Where(item => item.UserId == student.Id)
                    .OrderByDescending(item => item.CreatedAt)
                    .Take(10)
                    .ToListAsync(),
                ReservationForm = new ReservationFormViewModel()
            };

            var rewardPoints = Math.Max(student.RewardPoints, student.Points);
            var totalSessions = student.TotalSessions > 0
                ? student.TotalSessions
                : Math.Max(ApplicationUser.DefaultSessionAllocation, student.RemainingSessions + student.TotalSessionsUsed);

            var completedSessions = viewModel.SessionHistory.Count(item => item.Status == "Completed");
            viewModel.Stats.AddRange(new[]
            {
                new DashboardCardViewModel
                {
                    Title = "Remaining Sessions",
                    Value = student.RemainingSessions.ToString(),
                    Subtitle = "Available sit-in credits",
                    AccentClass = "accent-emerald"
                },
                new DashboardCardViewModel
                {
                    Title = "Total Sessions",
                    Value = totalSessions.ToString(),
                    Subtitle = "Initial and reward-converted sessions",
                    AccentClass = "accent-amber"
                },
                new DashboardCardViewModel
                {
                    Title = "Reward Points",
                    Value = rewardPoints.ToString(),
                    Subtitle = $"{viewModel.RewardTimeline.Count} reward transactions",
                    AccentClass = "accent-rose"
                },
                new DashboardCardViewModel
                {
                    Title = "Completed Sessions",
                    Value = completedSessions.ToString(),
                    Subtitle = "Finished laboratory visits",
                    AccentClass = "accent-sky"
                }
            });

            return View(viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> Announcements()
        {
            var announcements = await _db.Announcements
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();
            return View(announcements);
        }

        [HttpGet]
        public async Task<IActionResult> GetAnnouncements()
        {
            var announcements = await _db.Announcements
                .OrderByDescending(item => item.CreatedAt)
                .Take(10)
                .Select(item => new
                {
                    item.Id,
                    item.Title,
                    item.Content,
                    item.PostedBy,
                    createdAt = item.CreatedAt.ToLocalTime().ToString("MMM dd, yyyy hh:mm tt")
                })
                .ToListAsync();

            return Json(announcements);
        }

        [HttpGet]
        public async Task<IActionResult> Reservations()
        {
            var student = await _userManager.GetUserAsync(User);
            if (student == null) return RedirectToAction("Login", "Account");

            var viewModel = new StudentDashboardViewModel
            {
                Student = student,
                Reservations = await _db.Reservations
                    .Where(r => r.StudentId == student.Id)
                    .OrderByDescending(r => r.CreatedAt)
                    .ToListAsync(),
                ReservationForm = new ReservationFormViewModel()
            };

            return View(viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> History()
        {
            var student = await _userManager.GetUserAsync(User);
            if (student == null) return RedirectToAction("Login", "Account");

            var model = new StudentDashboardViewModel
            {
                Student = student,
                SessionHistory = await _db.SitInSessions
                    .Where(s => s.StudentId == student.Id)
                    .OrderByDescending(s => s.TimeIn)
                    .ToListAsync(),
                Feedback = await _db.Feedback
                    .Where(f => f.StudentId == student.Id)
                    .OrderByDescending(f => f.CreatedAt)
                    .ToListAsync()
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> GetMyNotifications()
        {
            var student = await _userManager.GetUserAsync(User);
            if (student == null) return Json(new List<object>());

            var notifications = await _db.Notifications
                .Where(n => n.UserId == student.Id)
                .OrderByDescending(n => n.CreatedAt)
                .Take(5)
                .Select(item => new
                {
                    item.Id,
                    item.Title,
                    item.Message,
                    item.Type,
                    item.IsRead,
                    createdAt = item.CreatedAt.ToLocalTime().ToString("MMM dd, hh:mm tt")
                })
                .ToListAsync();

            return Json(notifications);
        }

        [HttpGet]
        public async Task<IActionResult> Summary()
        {
            var student = await _userManager.GetUserAsync(User);
            if (student == null) return Unauthorized();

            NormalizeStudentSessionState(student);
            var unreadNotifications = await _db.Notifications.CountAsync(item => item.UserId == student.Id && !item.IsRead);
            var activeSession = await _db.SitInSessions
                .Where(item => item.StudentId == student.Id && item.Status == "Active")
                .OrderByDescending(item => item.TimeIn)
                .Select(item => new
                {
                    item.Id,
                    item.LabName,
                    item.Purpose,
                    timeIn = item.TimeIn.ToLocalTime().ToString("MMM dd, hh:mm tt")
                })
                .FirstOrDefaultAsync();

            return Json(new
            {
                remainingSessions = student.RemainingSessions,
                rewardPoints = Math.Max(student.RewardPoints, student.Points),
                totalSessions = student.TotalSessions,
                unreadNotifications,
                activeSession
            });
        }

        [HttpGet]
        public async Task<IActionResult> GetAvailableSeats(string labName, DateTime date, string startTime, string endTime)
        {
            if (string.IsNullOrWhiteSpace(labName)) return Json(new List<object>());

            // HTML time inputs send "HH:mm" — parse manually since TimeSpan binding requires "HH:mm:ss"
            if (!TimeSpan.TryParse(startTime, out var start) || !TimeSpan.TryParse(endTime, out var end))
                return Json(new List<object>());

            // Define 50 seats for each lab (A1-A10, B1-B10, C1-C10, D1-D10, E1-E10)
            var allSeats = new List<string>();
            foreach (var row in new[] { "A", "B", "C", "D", "E" })
            {
                for (int i = 1; i <= 10; i++)
                {
                    allSeats.Add($"{row}{i}");
                }
            }

            // For Postgres/Npgsql, we should avoid .Date in LINQ when possible and ensure UTC kind
            var startDate = DateTime.SpecifyKind(date.Date, DateTimeKind.Utc);
            var endDate = startDate.AddDays(1);

            var disabledPCs = await _db.LabPCs
                .Where(p => p.LabName == labName && !p.IsAvailable)
                .Select(p => p.PCNumber)
                .ToListAsync();

            var reservedSeats = await _db.Reservations
                .Where(r => r.LabName == labName &&
                            r.ReservationDate >= startDate &&
                            r.ReservationDate < endDate &&
                            r.Status != "Denied" && r.Status != "Cancelled" &&
                            start < r.EndTime && end > r.StartTime)
                .Select(r => r.SeatNumber)
                .ToListAsync();

            var result = allSeats.Select(s => new
            {
                seatNumber = s,
                isAvailable = !disabledPCs.Contains(s) && !reservedSeats.Any(rs => rs.Equals(s, StringComparison.OrdinalIgnoreCase)),
                isDisabled = disabledPCs.Contains(s)
            });

            return Json(result);
        }

        // =================================================================================
        // PROFILE MANAGEMENT
        // =================================================================================

        [HttpPost]
        public async Task<IActionResult> UploadProfilePicture(IFormFile file)
        {
            var student = await _userManager.GetUserAsync(User);
            if (student == null) return Unauthorized();

            if (file != null && file.Length > 0)
            {
                var uploadsPath = Path.Combine(_environment.WebRootPath, "uploads", "profiles");
                if (!Directory.Exists(uploadsPath)) Directory.CreateDirectory(uploadsPath);

                var extension = Path.GetExtension(file.FileName).ToLower();
                var fileName = $"{student.Id}{extension}";
                var filePath = Path.Combine(uploadsPath, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                student.ProfilePicture = $"/uploads/profiles/{fileName}";
                await _userManager.UpdateAsync(student);

                await _liveUpdates.AdminDataChangedAsync("student-profile-updated");
                await _liveUpdates.StudentDataChangedAsync(student.Id, "profile-updated");

                return Json(new { success = true, profilePictureUrl = student.ProfilePicture });
            }

            return Json(new { success = false, message = "No file uploaded." });
        }

        [HttpGet]
        public async Task<IActionResult> EditProfile()
        {
            var student = await _userManager.GetUserAsync(User);
            if (student == null) return RedirectToAction("Login", "Account");

            var model = new StudentProfileViewModel
            {
                Id = student.Id,
                IdNumber = student.IdNumber,
                FirstName = student.FirstName,
                MiddleName = student.MiddleName,
                LastName = student.LastName,
                Email = student.Email ?? string.Empty,
                Course = student.Course,
                YearLevel = student.YearLevel,
                Address = student.Address,
                CurrentProfilePicture = student.ProfilePicture
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(StudentProfileViewModel model)
        {
            var student = await _userManager.GetUserAsync(User);
            if (student == null) return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                model.CurrentProfilePicture = student.ProfilePicture;
                return View(model);
            }

            if (!await _userManager.CheckPasswordAsync(student, model.CurrentPassword))
            {
                ModelState.AddModelError(nameof(model.CurrentPassword), "Current password is incorrect.");
                model.CurrentProfilePicture = student.ProfilePicture; // Maintain the image
                return View(model);
            }

            var normalizedEmail = model.Email.Trim().ToUpperInvariant();
            var emailInUse = await _userManager.Users.AnyAsync(item =>
                item.Id != student.Id &&
                item.NormalizedEmail == normalizedEmail);
            if (emailInUse)
            {
                ModelState.AddModelError(nameof(model.Email), "That email address is already in use.");
                model.CurrentProfilePicture = student.ProfilePicture;
                return View(model);
            }

            if (model.ProfilePicture != null && model.ProfilePicture.Length > 0)
            {
                var uploadsPath = Path.Combine(_environment.WebRootPath, "uploads", "profiles");
                if (!Directory.Exists(uploadsPath)) Directory.CreateDirectory(uploadsPath);

                var extension = Path.GetExtension(model.ProfilePicture.FileName).ToLower();
                // Use a unique filename (Student ID + extension)
                var fileName = $"{student.Id}{extension}";
                var filePath = Path.Combine(uploadsPath, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await model.ProfilePicture.CopyToAsync(stream);
                }
                student.ProfilePicture = $"/uploads/profiles/{fileName}";
            }

            student.FirstName = model.FirstName;
            student.MiddleName = model.MiddleName;
            student.LastName = model.LastName;
            student.Email = model.Email;
            student.NormalizedEmail = model.Email.ToUpperInvariant();
            student.Course = model.Course;
            student.YearLevel = model.YearLevel;
            student.Address = model.Address;

            var updateResult = await _userManager.UpdateAsync(student);
            if (!updateResult.Succeeded)
            {
                foreach (var error in updateResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                model.CurrentProfilePicture = student.ProfilePicture;
                return View(model);
            }

            if (!string.IsNullOrWhiteSpace(model.NewPassword))
            {
                var passwordResult = await _userManager.ChangePasswordAsync(student, model.CurrentPassword, model.NewPassword);
                if (!passwordResult.Succeeded)
                {
                    foreach (var error in passwordResult.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                    model.CurrentProfilePicture = student.ProfilePicture;
                    return View(model);
                }
                await _signInManager.RefreshSignInAsync(student);
            }

            await _liveUpdates.AdminDataChangedAsync("student-profile-updated");
            await _liveUpdates.StudentDataChangedAsync(student.Id, "profile-updated");

            TempData["SuccessMessage"] = "Profile updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        // =================================================================================
        // RESERVATIONS
        // =================================================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateReservation([Bind(Prefix = "ReservationForm")] ReservationFormViewModel model)
        {
            var student = await _userManager.GetUserAsync(User);
            if (student == null) return RedirectToAction("Login", "Account");

            NormalizeStudentSessionState(student);
            var reservationDate = DateTime.SpecifyKind(model.ReservationDate.Date, DateTimeKind.Utc);
            var labName = (model.LabName ?? string.Empty).Trim();
            var seatNumber = (model.SeatNumber ?? string.Empty).Trim().ToUpperInvariant();
            var purpose = (model.Purpose ?? string.Empty).Trim();
            var notes = string.IsNullOrWhiteSpace(model.Notes) ? null : model.Notes.Trim();

            if (student.RemainingSessions <= 0)
            {
                TempData["ErrorMessage"] = "You do not have any remaining sit-in sessions available for reservation.";
                return RedirectToAction(nameof(Reservations));
            }

            if (!ModelState.IsValid || string.IsNullOrWhiteSpace(labName) || string.IsNullOrWhiteSpace(seatNumber) ||
                string.IsNullOrWhiteSpace(purpose) || model.EndTime <= model.StartTime || reservationDate < DateTime.UtcNow.Date)
            {
                TempData["ErrorMessage"] = "Please submit a valid future reservation time slot.";
                return RedirectToAction(nameof(Reservations));
            }

            var sameSeatReservations = await _db.Reservations
                .Where(item => item.LabName == labName && item.SeatNumber == seatNumber &&
                               item.ReservationDate >= reservationDate && item.ReservationDate < reservationDate.AddDays(1) &&
                               item.Status != "Denied" && item.Status != "Cancelled")
                .ToListAsync();

            if (sameSeatReservations.Any(item => model.StartTime < item.EndTime && model.EndTime > item.StartTime))
            {
                TempData["ErrorMessage"] = "That time slot is already reserved for the selected laboratory.";
                return RedirectToAction(nameof(Reservations));
            }

            var studentReservations = await _db.Reservations
                .Where(item => item.StudentId == student.Id && item.ReservationDate >= reservationDate &&
                                item.ReservationDate < reservationDate.AddDays(1) &&
                                item.Status != "Denied" && item.Status != "Cancelled")
                .ToListAsync();

            if (studentReservations.Any(item => model.StartTime < item.EndTime && model.EndTime > item.StartTime))
            {
                TempData["ErrorMessage"] = "You already have another reservation during that time slot.";
                return RedirectToAction(nameof(Reservations));
            }

            var isPCDisabled = await _db.LabPCs.AnyAsync(p => p.LabName == labName && p.PCNumber == seatNumber && !p.IsAvailable);
            if (isPCDisabled)
            {
                TempData["ErrorMessage"] = $"PC #{seatNumber} is currently unavailable. Please choose another.";
                return RedirectToAction(nameof(Reservations));
            }

            var reservation = new Reservation
            {
                StudentId = student.Id,
                LabName = labName,
                ReservationDate = reservationDate,
                StartTime = model.StartTime,
                EndTime = model.EndTime,
                Purpose = purpose,
                LanguageUsed = model.LanguageUsed,
                Notes = notes,
                SeatNumber = seatNumber,
                Status = "Pending",
                CreatedAt = DateTime.UtcNow
            };

            _db.Reservations.Add(reservation);
            _db.Notifications.Add(new NotificationItem
            {
                UserId = student.Id,
                Title = "Reservation submitted",
                Message = $"Your reservation for {reservation.LabName} seat {reservation.SeatNumber} on {reservation.ReservationDate:MMM dd, yyyy} is pending admin approval.",
                Type = "Info",
                CreatedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();
            await _liveUpdates.AdminDataChangedAsync("reservation-created");
            await _liveUpdates.StudentDataChangedAsync(student.Id, "reservation-created");

            TempData["SuccessMessage"] = "Reservation submitted successfully.";
            return RedirectToAction(nameof(Reservations)); // Redirect to Reservations page instead of Index
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelReservation(int id)
        {
            var student = await _userManager.GetUserAsync(User);
            if (student == null) return RedirectToAction("Login", "Account");

            var reservation = await _db.Reservations.FirstOrDefaultAsync(item => item.Id == id && item.StudentId == student.Id);
            if (reservation == null) return NotFound();

            if (reservation.Status == "Completed" || reservation.Status == "InProgress")
            {
                TempData["ErrorMessage"] = "This reservation can no longer be cancelled.";
                return RedirectToAction(nameof(Reservations));
            }

            reservation.Status = "Cancelled";
            reservation.ReviewedAt = DateTime.UtcNow;
            reservation.ReviewRemarks = "Cancelled by student.";
            await _db.SaveChangesAsync();
            await _liveUpdates.AdminDataChangedAsync("reservation-cancelled");
            await _liveUpdates.StudentDataChangedAsync(student.Id, "reservation-cancelled");

            TempData["SuccessMessage"] = "Reservation cancelled.";
            return RedirectToAction(nameof(Reservations));
        }

        // =================================================================================
        // FEEDBACK & NOTIFICATIONS
        // =================================================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitFeedback(FeedbackInputViewModel model)
        {
            var student = await _userManager.GetUserAsync(User);
            if (student == null) return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Please complete the feedback form.";
                return RedirectToAction(nameof(Index));
            }

            var session = await _db.SitInSessions
                .FirstOrDefaultAsync(item => item.Id == model.SitInSessionId && item.StudentId == student.Id);
            if (session == null) return NotFound();

            if (session.Status != "Completed")
            {
                TempData["ErrorMessage"] = "Feedback can only be submitted for completed sessions.";
                return RedirectToAction(nameof(Index));
            }

            var hasExistingStudentFeedback = await _db.Feedback.AnyAsync(item =>
                item.SitInSessionId == session.Id && item.StudentId == student.Id && item.AdminId == null);
            if (hasExistingStudentFeedback)
            {
                TempData["ErrorMessage"] = "You have already submitted feedback for this session.";
                return RedirectToAction(nameof(Index));
            }

            _db.Feedback.Add(new Feedback
            {
                SitInSessionId = session.Id,
                StudentId = student.Id,
                Rating = model.Rating,
                Comments = model.Comments.Trim(),
                CreatedAt = DateTime.UtcNow
            });

            _db.Notifications.Add(new NotificationItem
            {
                UserId = student.Id,
                Title = "Feedback submitted",
                Message = $"Your feedback for the {session.LabName} sit-in session has been recorded.",
                Type = "Success",
                CreatedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();
            await _liveUpdates.AdminDataChangedAsync("student-feedback-submitted");
            await _liveUpdates.StudentDataChangedAsync(student.Id, "feedback-submitted");

            TempData["SuccessMessage"] = "Feedback submitted successfully.";
            return RedirectToAction(nameof(History));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkNotificationRead(int id)
        {
            var student = await _userManager.GetUserAsync(User);
            if (student == null) return RedirectToAction("Login", "Account");

            var notification = await _db.Notifications.FirstOrDefaultAsync(item => item.Id == id && item.UserId == student.Id);
            if (notification != null)
            {
                notification.IsRead = true;
                await _db.SaveChangesAsync();
                await _liveUpdates.StudentDataChangedAsync(student.Id, "notification-read");
            }

            return RedirectToAction(nameof(Index));
        }

        private static void NormalizeStudentSessionState(ApplicationUser student)
        {
            if (student.TotalSessions <= 0)
            {
                student.TotalSessions = Math.Max(
                    ApplicationUser.DefaultSessionAllocation,
                    student.RemainingSessions + student.TotalSessionsUsed);
            }

            if (student.RemainingSessions < 0) student.RemainingSessions = 0;
            if (student.RewardPoints < 0) student.RewardPoints = 0;
            if (student.Points < 0) student.Points = 0;
        }
    }
}
