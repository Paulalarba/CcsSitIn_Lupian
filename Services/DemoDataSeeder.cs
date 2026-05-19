using ALARBA_SITIN_SYSTEM.Models;
using ALARBA_SITIN_SYSTEM.Models.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ALARBA_SITIN_SYSTEM.Services
{
    public static class DemoDataSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            await db.Database.EnsureDeletedAsync();
            await db.Database.EnsureCreatedAsync();

            foreach (var role in new[] { "Admin", "Student" })
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            var adminUser = await userManager.FindByNameAsync("CSSADMIN123");
            if (adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = "CSSADMIN123",
                    Email = "admin@ccs.edu",
                    IdNumber = "CSSADMIN123",
                    FirstName = "Laboratory",
                    LastName = "Administrator",
                    Course = "Administration",
                    YearLevel = "N/A",
                    Address = "Main Computer Laboratory",
                    EmailConfirmed = true,
                    RegisteredAt = DateTime.UtcNow
                };

                var result = await userManager.CreateAsync(adminUser, "Admin@123");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }
            }

            if (adminUser != null && !await db.Admins.AnyAsync())
            {
                db.Admins.Add(new Admin
                {
                    UserId = adminUser.Id,
                    Position = "Laboratory Administrator",
                    CreatedAt = DateTime.UtcNow
                });
            }

            var seededStudents = new[]
            {
                new { IdNumber = "2024-0001", First = "Aira", Last = "Santos", Course = "BSIT", Year = "3", Sessions = 24, Points = 40 },
                new { IdNumber = "2024-0002", First = "Jiro", Last = "Cruz", Course = "BSCS", Year = "2", Sessions = 27, Points = 28 },
                new { IdNumber = "2024-0003", First = "Mika", Last = "Valdez", Course = "BSIS", Year = "4", Sessions = 18, Points = 62 }
            };

            foreach (var item in seededStudents)
            {
                var user = await userManager.FindByNameAsync(item.IdNumber);
                if (user == null)
                {
                    user = new ApplicationUser
                    {
                        UserName = item.IdNumber,
                        Email = $"{item.IdNumber.Replace("-", string.Empty)}@student.local",
                        IdNumber = item.IdNumber,
                        FirstName = item.First,
                        LastName = item.Last,
                        Course = item.Course,
                        YearLevel = item.Year,
                        Address = "Sample Address",
                        RemainingSessions = item.Sessions,
                        TotalSessionsUsed = 30 - item.Sessions,
                        Points = item.Points,
                        EmailConfirmed = true,
                        RegisteredAt = DateTime.UtcNow.AddDays(-20)
                    };

                    var result = await userManager.CreateAsync(user, "Student@123");
                    if (result.Succeeded)
                    {
                        await userManager.AddToRoleAsync(user, "Student");
                    }
                }

                if (user != null && !await userManager.IsInRoleAsync(user, "Student"))
                {
                    await userManager.AddToRoleAsync(user, "Student");
                }

                if (user != null && !await db.Students.AnyAsync(x => x.UserId == user.Id))
                {
                    db.Students.Add(new Student
                    {
                        UserId = user.Id,
                        EmergencyContactName = "Parent Guardian",
                        EmergencyContactNumber = "09123456789"
                    });
                }
            }

            if (!await db.LabRules.AnyAsync())
            {
                db.LabRules.AddRange(
                    new LabRule { Title = "Wear your ID", Description = "Present your school ID before using any workstation.", DisplayOrder = 1 },
                    new LabRule { Title = "No food or drinks", Description = "Keep all food, drinks, and liquids away from lab equipment.", DisplayOrder = 2 },
                    new LabRule { Title = "Follow reservation time", Description = "Arrive on time and log out promptly to respect other reservations.", DisplayOrder = 3 },
                    new LabRule { Title = "Academic use only", Description = "Use the laboratory for approved coursework, research, and school-related activities.", DisplayOrder = 4 }
                );
            }

            if (!await db.Announcements.AnyAsync())
            {
                db.Announcements.AddRange(
                    new Announcement
                    {
                        Title = "Welcome to the Sit-In Portal",
                        Content = "Use the reservation panel to book a computer lab slot, then wait for admin approval before your visit.",
                        PostedBy = "Laboratory Administrator",
                        Audience = "All",
                        CreatedAt = DateTime.UtcNow.AddDays(-2),
                        AdminId = adminUser?.Id
                    },
                    new Announcement
                    {
                        Title = "Extended Lab Hours",
                        Content = "Computer Laboratory 2 is open until 7:00 PM this week for capstone consultations.",
                        PostedBy = "Laboratory Administrator",
                        Audience = "Students",
                        CreatedAt = DateTime.UtcNow.AddDays(-1),
                        AdminId = adminUser?.Id
                    }
                );
            }

            await db.SaveChangesAsync();

            if (!await db.LabPCs.AnyAsync())
            {
                var labs = new[] { "lab502", "lab504", "lab506", "maclab" };
                foreach (var labName in labs)
                {
                    // Create 50 PCs for each lab (A1-E10)
                    for (int i = 1; i <= 10; i++)
                    {
                        db.LabPCs.Add(new LabPC { LabName = labName, PCNumber = $"A{i}", IsAvailable = true });
                        db.LabPCs.Add(new LabPC { LabName = labName, PCNumber = $"B{i}", IsAvailable = true });
                        db.LabPCs.Add(new LabPC { LabName = labName, PCNumber = $"C{i}", IsAvailable = true });
                        db.LabPCs.Add(new LabPC { LabName = labName, PCNumber = $"D{i}", IsAvailable = true });
                        db.LabPCs.Add(new LabPC { LabName = labName, PCNumber = $"E{i}", IsAvailable = true });
                    }
                }
                await db.SaveChangesAsync();
            }

            if (!await db.Reservations.AnyAsync())
            {
                var students = await userManager.GetUsersInRoleAsync("Student");
                var firstStudent = students.FirstOrDefault();
                var secondStudent = students.Skip(1).FirstOrDefault();

                if (firstStudent != null)
                {
                    db.Reservations.Add(new Reservation
                    {
                        StudentId = firstStudent.Id,
                        LabName = "Programming Lab A",
                        ReservationDate = DateTime.Today.AddDays(1),
                        StartTime = new TimeSpan(9, 0, 0),
                        EndTime = new TimeSpan(11, 0, 0),
                        Purpose = "Database project development",
                        Notes = "Needs SQL Server and Visual Studio",
                        Status = "Pending",
                        CreatedAt = DateTime.UtcNow
                    });

                    db.Notifications.Add(new NotificationItem
                    {
                        UserId = firstStudent.Id,
                        Title = "Welcome",
                        Message = "Your account is ready. Review the lab rules before sending your first reservation.",
                        Type = "Info",
                        CreatedAt = DateTime.UtcNow.AddHours(-12)
                    });
                }

                if (secondStudent != null)
                {
                    var approvedReservation = new Reservation
                    {
                        StudentId = secondStudent.Id,
                        LabName = "Networking Lab",
                        ReservationDate = DateTime.Today,
                        StartTime = new TimeSpan(13, 0, 0),
                        EndTime = new TimeSpan(15, 0, 0),
                        Purpose = "Packet tracer activity",
                        Status = "Approved",
                        ReviewedByAdminId = adminUser?.Id,
                        ReviewedAt = DateTime.UtcNow.AddHours(-6),
                        ReviewRemarks = "Proceed to the lab five minutes before your slot.",
                        CreatedAt = DateTime.UtcNow.AddDays(-1)
                    };
                    db.Reservations.Add(approvedReservation);
                    await db.SaveChangesAsync();

                    var completedSession = new SitInSession
                    {
                        StudentId = secondStudent.Id,
                        ReservationId = approvedReservation.Id,
                        LabName = approvedReservation.LabName,
                        Purpose = approvedReservation.Purpose,
                        TimeIn = DateTime.UtcNow.AddHours(-5),
                        TimeOut = DateTime.UtcNow.AddHours(-3),
                        Status = "Completed",
                        ApprovedByAdminId = adminUser?.Id,
                        ApprovedAt = DateTime.UtcNow.AddHours(-5),
                        PointsAwarded = 8,
                        Notes = "Finished activity successfully."
                    };
                    db.SitInSessions.Add(completedSession);
                    await db.SaveChangesAsync();

                    db.Feedback.Add(new Feedback
                    {
                        SitInSessionId = completedSession.Id,
                        StudentId = secondStudent.Id,
                        AdminId = adminUser?.Id,
                        Rating = 5,
                        Comments = "Good workstation care and timely log-out. Keep it up.",
                        CreatedAt = DateTime.UtcNow.AddHours(-2)
                    });

                    db.RewardPoints.Add(new RewardPoint
                    {
                        StudentId = secondStudent.Id,
                        SitInSessionId = completedSession.Id,
                        Points = 8,
                        Source = "Completed sit-in session",
                        Notes = "Automatic reward after successful lab usage.",
                        AwardedByAdminId = adminUser?.Id,
                        AwardedAt = DateTime.UtcNow.AddHours(-2)
                    });

                    db.Notifications.Add(new NotificationItem
                    {
                        UserId = secondStudent.Id,
                        Title = "Feedback posted",
                        Message = "Your latest sit-in session has been reviewed and points were added to your account.",
                        Type = "Success",
                        CreatedAt = DateTime.UtcNow.AddHours(-2)
                    });
                }
            }

            await db.SaveChangesAsync();
        }
    }
}
