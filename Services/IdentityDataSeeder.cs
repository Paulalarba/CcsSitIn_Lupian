using ALARBA_SITIN_SYSTEM.Models;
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

            const string adminUserName = "CSSADMIN123";
            const string adminEmail = "admin@ccs.edu";
            const string adminPassword = "Admin@123";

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
    }
}
