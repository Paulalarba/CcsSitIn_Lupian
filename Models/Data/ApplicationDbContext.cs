using ALARBA_SITIN_SYSTEM.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ALARBA_SITIN_SYSTEM.Models.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Student> Students => Set<Student>();
        public DbSet<Admin> Admins => Set<Admin>();
        public DbSet<Announcement> Announcements => Set<Announcement>();
        public DbSet<Reservation> Reservations => Set<Reservation>();
        public DbSet<SitInSession> SitInSessions => Set<SitInSession>();
        public DbSet<Feedback> Feedback => Set<Feedback>();
        public DbSet<RewardPoint> RewardPoints => Set<RewardPoint>();
        public DbSet<NotificationItem> Notifications => Set<NotificationItem>();
        public DbSet<LabRule> LabRules => Set<LabRule>();
        public DbSet<LabPC> LabPCs => Set<LabPC>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<LabPC>()
                .HasIndex(pc => new { pc.LabName, pc.PCNumber })
                .IsUnique();

            builder.Entity<ApplicationUser>()
                .HasIndex(user => user.IdNumber)
                .IsUnique();

            builder.Entity<Student>()
                .HasIndex(student => student.UserId)
                .IsUnique();

            builder.Entity<Admin>()
                .HasIndex(admin => admin.UserId)
                .IsUnique();

            builder.Entity<Reservation>()
                .HasOne(reservation => reservation.Student)
                .WithMany()
                .HasForeignKey(reservation => reservation.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<SitInSession>()
                .HasOne(session => session.Student)
                .WithMany()
                .HasForeignKey(session => session.StudentId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<SitInSession>()
                .HasOne(session => session.Reservation)
                .WithMany()
                .HasForeignKey(session => session.ReservationId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<Feedback>()
                .HasOne(item => item.SitInSession)
                .WithMany()
                .HasForeignKey(item => item.SitInSessionId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<RewardPoint>()
                .HasOne(item => item.SitInSession)
                .WithMany()
                .HasForeignKey(item => item.SitInSessionId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<RewardPoint>()
                .HasIndex(item => item.SitInSessionId)
                .IsUnique()
                .HasFilter("\"SitInSessionId\" IS NOT NULL");
        }
    }
}
