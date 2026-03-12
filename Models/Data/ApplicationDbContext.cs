using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ALARBA_SITIN_SYSTEM.Models;
namespace ALARBA_SITIN_SYSTEM.Models.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Fix Identity table names for PostgreSQL (optional but recommended)
            builder.HasDefaultSchema("public");

            // Make IdNumber unique
            builder.Entity<ApplicationUser>()
                .HasIndex(u => u.IdNumber)
                .IsUnique();
        }
    }
}
