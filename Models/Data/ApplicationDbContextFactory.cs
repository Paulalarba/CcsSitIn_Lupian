using ALARBA_SITIN_SYSTEM.Models.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ALARBA_SITIN_SYSTEM
{
    public class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
    {
        public ApplicationDbContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
            optionsBuilder.UseNpgsql("Host=paulprojectdb2004-paulproject2004.e.aivencloud.com;Database=defaultdb;Username=avnadmin;Password=AVNS_tIw8bWs4p_PA0qkx50h;Port=23295;SSL Mode=Require;Trust Server Certificate=True;");

            return new ApplicationDbContext(optionsBuilder.Options);
        }
    }
}
