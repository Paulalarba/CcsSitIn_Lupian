using ALARBA_SITIN_SYSTEM.Models;
using ALARBA_SITIN_SYSTEM.Models.Data;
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
        private readonly IWebHostEnvironment _env;

        public StudentController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ApplicationDbContext db,
            IWebHostEnvironment env)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _db = db;
            _env = env;
        }

        // ── Index ──
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return RedirectToAction("Login", "Account");

            // Force a fresh DB read so the latest ProfilePicture is always shown
            var freshUser = await _userManager.FindByIdAsync(user.Id);
            if (freshUser == null)
                return RedirectToAction("Login", "Account");

            return View("~/Views/Student/Index.cshtml", freshUser);
        }

        // ── Announcements ──
        [HttpGet]
        public async Task<IActionResult> GetAnnouncements()
        {
            var announcements = await _db.Announcements
                .OrderByDescending(a => a.CreatedAt)
                .Take(5)
                .Select(a => new
                {
                    a.Content,
                    a.PostedBy,
                    CreatedAt = a.CreatedAt.ToString("yyyy-MMM-dd")
                })
                .ToListAsync();

            return Json(announcements);
        }

        // ── Edit Profile GET ──
        [HttpGet]
        public async Task<IActionResult> EditProfile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return RedirectToAction("Login", "Account");

            var model = new EditProfileViewModel
            {
                Id = user.Id,
                IdNumber = user.IdNumber,
                FirstName = user.FirstName,
                MiddleName = user.MiddleName,
                LastName = user.LastName,
                Email = user.Email ?? string.Empty,
                Course = user.Course,
                YearLevel = user.YearLevel,
                Address = user.Address,
                CurrentProfilePicture = user.ProfilePicture
            };

            return View(model);
        }

        // ── Edit Profile POST ──
        [HttpPost]
        public async Task<IActionResult> EditProfile(EditProfileViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return RedirectToAction("Login", "Account");

            // Verify current password first
            var passwordCheck = await _userManager.CheckPasswordAsync(user, model.CurrentPassword);
            if (!passwordCheck)
            {
                ModelState.AddModelError("CurrentPassword", "Current password is incorrect.");
                model.CurrentProfilePicture = user.ProfilePicture;
                return View(model);
            }

            // ── Handle profile picture upload ──
            if (model.ProfilePicture != null && model.ProfilePicture.Length > 0)
            {
                var allowedTypes = new[] { "image/jpeg", "image/png", "image/webp", "image/gif" };
                if (!allowedTypes.Contains(model.ProfilePicture.ContentType.ToLower()))
                {
                    ModelState.AddModelError("ProfilePicture", "Only JPG, PNG, WEBP, or GIF images are allowed.");
                    model.CurrentProfilePicture = user.ProfilePicture;
                    return View(model);
                }

                if (model.ProfilePicture.Length > 2 * 1024 * 1024)
                {
                    ModelState.AddModelError("ProfilePicture", "Image must be 2MB or smaller.");
                    model.CurrentProfilePicture = user.ProfilePicture;
                    return View(model);
                }

                var webRoot = _env.WebRootPath
                              ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");

                // Delete the previous image file if one exists
                if (!string.IsNullOrEmpty(user.ProfilePicture))
                {
                    var oldPath = Path.Combine(webRoot,
                        user.ProfilePicture.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                    if (System.IO.File.Exists(oldPath))
                        System.IO.File.Delete(oldPath);
                }

                // Save to wwwroot/images/profiles/ — create the folder if it doesn't exist
                var uploadsFolder = Path.Combine(webRoot, "uploads", "profiles");
                Directory.CreateDirectory(uploadsFolder);

                var ext = Path.GetExtension(model.ProfilePicture.FileName);
                var fileName = $"{user.Id}{ext}";
                var filePath = Path.Combine(uploadsFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                    await model.ProfilePicture.CopyToAsync(stream);

                // Store a root-relative path — works with <img src="..."> directly
                user.ProfilePicture = $"/uploads/profiles/{fileName}";
            }

            // ── Update profile fields ──
            user.FirstName = model.FirstName;
            user.MiddleName = model.MiddleName;
            user.LastName = model.LastName;
            user.Course = model.Course;
            user.YearLevel = model.YearLevel;
            user.Address = model.Address;

            // ── Update email directly (do NOT use SetEmailAsync) ──
            // SetEmailAsync calls UpdateSecurityStampAsync which invalidates the
            // auth cookie. On the next request GetUserAsync(User) returns null,
            // and _StudentHeader.cshtml crashes with a NullReferenceException —
            // causing exit code 0xffffffff. Instead, update both fields manually
            // so Identity stays consistent without touching the security stamp.
            if (user.Email != model.Email)
            {
                user.Email = model.Email;
                user.NormalizedEmail = model.Email.ToUpperInvariant();
            }

            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                foreach (var error in updateResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                model.CurrentProfilePicture = user.ProfilePicture;
                return View(model);
            }

            // ── Change password if provided ──
            // ChangePasswordAsync updates the security stamp (expected when
            // password changes). Re-sign-in immediately after so the new stamp
            // is written into the cookie and the user stays logged in.
            if (!string.IsNullOrWhiteSpace(model.NewPassword))
            {
                var passwordResult = await _userManager.ChangePasswordAsync(
                    user, model.CurrentPassword, model.NewPassword);

                if (!passwordResult.Succeeded)
                {
                    foreach (var error in passwordResult.Errors)
                        ModelState.AddModelError(string.Empty, error.Description);
                    model.CurrentProfilePicture = user.ProfilePicture;
                    return View(model);
                }

                // Refresh the cookie so the new security stamp is reflected
                // without triggering another UpdateSecurityStamp rotation.
                // RefreshSignInAsync is the correct API — it does NOT call
                // UpdateAsync again, so it won't cause a second ConcurrencyStamp
                // rotation that would make the cookie stale and crash the app.
                await _signInManager.RefreshSignInAsync(user);
            }

            TempData["ProfileSuccess"] = "Profile updated successfully!";
            return RedirectToAction("Index");
        }
    }
}