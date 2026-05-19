using ALARBA_SITIN_SYSTEM.Models;
using ALARBA_SITIN_SYSTEM.Models.Data;
using ALARBA_SITIN_SYSTEM.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ALARBA_SITIN_SYSTEM.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ApplicationDbContext _db;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ApplicationDbContext db)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _db = db;
        }

        [HttpGet]
        public IActionResult Login()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return User.IsInRole("Admin")
                    ? RedirectToAction("Index", "Admin")
                    : RedirectToAction("Index", "Student");
            }

            return View(new LoginViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(
                model.IdNumber,
                model.Password,
                isPersistent: false,
                lockoutOnFailure: false);

            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, "Invalid ID number or password.");
                return View(model);
            }

            var user = await _userManager.FindByNameAsync(model.IdNumber);
            if (user != null)
            {
                user.LastLoginAt = DateTime.UtcNow;
                await _userManager.UpdateAsync(user);
            }

            return user != null && await _userManager.IsInRoleAsync(user, "Admin")
                ? RedirectToAction("Index", "Admin")
                : RedirectToAction("Index", "Student");
        }

        [HttpGet]
        public IActionResult Register() => View(new RegisterViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (await _userManager.Users.AnyAsync(user => user.IdNumber == model.IdNumber))
            {
                ModelState.AddModelError(nameof(model.IdNumber), "That ID number is already registered.");
                return View(model);
            }

            var user = new ApplicationUser
            {
                UserName = model.IdNumber,
                Email = model.Email,
                IdNumber = model.IdNumber,
                FirstName = model.FirstName,
                MiddleName = model.MiddleName,
                LastName = model.LastName,
                Course = model.Course,
                YearLevel = model.YearLevel,
                Address = model.Address,
                TotalSessions = ApplicationUser.DefaultSessionAllocation,
                RemainingSessions = ApplicationUser.DefaultSessionAllocation,
                RewardPoints = 0,
                Points = 0,
                RegisteredAt = DateTime.UtcNow,
                EmailConfirmed = true
            };

            var result = await _userManager.CreateAsync(user, model.Password);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(model);
            }

            await _userManager.AddToRoleAsync(user, "Student");

            _db.Students.Add(new Student
            {
                UserId = user.Id,
                EmergencyContactName = "Not set",
                EmergencyContactNumber = "Not set"
            });

            _db.Notifications.Add(new NotificationItem
            {
                UserId = user.Id,
                Title = "Registration complete",
                Message = "Your student account is active. You can now submit a reservation request.",
                Type = "Success",
                CreatedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();

            TempData["SuccessMessage"] = "Account created successfully. Sign in using your ID number.";
            return RedirectToAction(nameof(Login));
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public IActionResult AccessDenied() => View();

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> LeaderboardData()
        {
            var top = await _db.Students
                .Select(s => s.User!)
                .OrderByDescending(u => u.Points)
                .ThenBy(u => u.LastName)
                .Take(10)
                .Select(u => new
                {
                    name = (u.LastName + ", " + u.FirstName).Trim(),
                    course = u.Course,
                    points = u.Points,
                    sessions = u.TotalSessionsUsed
                })
                .ToListAsync();

            return Json(top);
        }
    }
}
