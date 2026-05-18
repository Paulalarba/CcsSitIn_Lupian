using ALARBA_SITIN_SYSTEM.Models;
using ALARBA_SITIN_SYSTEM.Models.Data;
using Microsoft.AspNetCore.Identity;

namespace ALARBA_SITIN_SYSTEM.Services
{
    public static class IdentityDataSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

            foreach (var role in new[] { "Admin", "Student" })
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            string adminUserName = Environment.GetEnvironmentVariable("ADMIN_USERNAME") ?? "CSSADMIN123";
            string adminEmail = Environment.GetEnvironmentVariable("ADMIN_EMAIL") ?? "admin@ccs.edu";
            string adminPassword = Environment.GetEnvironmentVariable("ADMIN_PASSWORD") ?? "Admin@123";

            var existingAdmin = await userManager.FindByNameAsync(adminUserName);
            if (existingAdmin == null)
            {
                var adminUser = new ApplicationUser
                {
                    UserName = adminUserName,
                    Email = adminEmail,
                    IdNumber = adminUserName,
                    FirstName = "CCS",
                    LastName = "Admin",
                    Course = "N/A",
                    YearLevel = "N/A",
                    Address = "CCS Department",
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(adminUser, adminPassword);
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }
            }

            var allUsers = userManager.Users.ToList();
            foreach (var user in allUsers)
            {
                var userRoles = await userManager.GetRolesAsync(user);
                if (userRoles.Count == 0)
                {
                    await userManager.AddToRoleAsync(user, "Student");
                }
            }
        }
        public static async Task SeedRulesAsync(ApplicationDbContext db)
        {
            if (db.LabRules.Any()) return; // Don't seed if rules already exist

            var rules = new List<LabRule>
    {
        // SIT-IN RULES
        new() { Title = "Sit-In Approval", Description = "Only authorized sit-in students with prior approval from the instructor are allowed.", DisplayOrder = 1 },
        new() { Title = "Conduct", Description = "Sit-in students must not disrupt the class or engage in side conversations.", DisplayOrder = 2 },
        new() { Title = "Devices", Description = "Mobile phones and other electronic devices must be set to silent mode.", DisplayOrder = 3 },
        new() { Title = "Computer Usage", Description = "Sit-in students must not use laboratory computers unless explicitly permitted.", DisplayOrder = 4 },
        new() { Title = "Seating", Description = "Seats are prioritized for enrolled students. Occupy vacant seats only.", DisplayOrder = 5 },
        new() { Title = "Participation", Description = "Participation is allowed only if the instructor permits.", DisplayOrder = 6 },
        new() { Title = "Cleanliness", Description = "Eating, drinking, or littering is strictly prohibited inside the classroom.", DisplayOrder = 7 },
        new() { Title = "Guidelines", Description = "Follow instructor guidelines and classroom rules at all times.", DisplayOrder = 8 },
        new() { Title = "Behavior", Description = "Disruptive behavior will not be tolerated.", DisplayOrder = 9 },
        new() { Title = "Compliance", Description = "Failure to follow rules may result in immediate removal.", DisplayOrder = 10 },
        
        // LAB RULES
        new() { Title = "Lab Decorum", Description = "Maintain silence and discipline. Switch off mobile phones and personal equipment.", DisplayOrder = 11 },
        new() { Title = "Gaming", Description = "Games are not allowed inside the lab (computer or card games).", DisplayOrder = 12 },
        new() { Title = "Internet Usage", Description = "Surfing is allowed only with permission. Downloading software is prohibited.", DisplayOrder = 13 },
        new() { Title = "Illicit Sites", Description = "Accessing pornographic or illicit websites is strictly prohibited.", DisplayOrder = 14 },
        new() { Title = "File Integrity", Description = "Deleting computer files or changing setup is a major offense.", DisplayOrder = 15 },
        new() { Title = "Time Usage", Description = "Observe 15-minute allowance. Otherwise, unit goes to sit-ins.", DisplayOrder = 16 },
        new() { Title = "Entry", Description = "Do not enter the lab unless the instructor is present.", DisplayOrder = 17 },
        new() { Title = "Bags", Description = "All bags must be deposited at the counter.", DisplayOrder = 18 },
        new() { Title = "Closing", Description = "Close all software programs at the end of class and return chairs.", DisplayOrder = 19 },
        new() { Title = "Vandalism", Description = "Chewing gum, eating, drinking, and smoking are prohibited.", DisplayOrder = 20 },
    };

            db.LabRules.AddRange(rules);
            await db.SaveChangesAsync();
        }

    }

}
