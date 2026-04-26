using ALARBA_SITIN_SYSTEM.Models.Data;

namespace ALARBA_SITIN_SYSTEM.Services
{
    /// <summary>
    /// No-op stub. Previously patched the SQLite schema for backward compatibility.
    /// Now that the project uses SQL Server with proper EF Core migrations, this class
    /// is retained only to avoid breaking any lingering call sites.
    /// </summary>
    public static class SqliteSchemaPatcher
    {
        public static Task PatchAsync(ApplicationDbContext dbContext)
        {
            // Nothing to do — SQL Server uses dotnet ef migrations instead.
            return Task.CompletedTask;
        }
    }
}
