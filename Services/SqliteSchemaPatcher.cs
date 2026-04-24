using ALARBA_SITIN_SYSTEM.Models.Data;
using Microsoft.EntityFrameworkCore;

namespace ALARBA_SITIN_SYSTEM.Services
{
    public static class SqliteSchemaPatcher
    {
        public static async Task PatchAsync(ApplicationDbContext dbContext)
        {
            if (!dbContext.Database.IsSqlite())
            {
                return;
            }

            var connection = dbContext.Database.GetDbConnection();
            await connection.OpenAsync();

            await EnsureColumnsAsync(dbContext, connection, "AspNetUsers", new Dictionary<string, string>
            {
                ["RegisteredAt"] = "TEXT NOT NULL DEFAULT '0001-01-01 00:00:00'",
                ["LastLoginAt"] = "TEXT NULL",
                ["TotalSessionsUsed"] = "INTEGER NOT NULL DEFAULT 0"
            });

            await EnsureColumnsAsync(dbContext, connection, "Notifications", new Dictionary<string, string>
            {
                ["Type"] = "TEXT NOT NULL DEFAULT 'Info'",
                ["IsRead"] = "INTEGER NOT NULL DEFAULT 0",
                ["CreatedAt"] = "TEXT NOT NULL DEFAULT '0001-01-01 00:00:00'"
            });

            await EnsureColumnsAsync(dbContext, connection, "Announcements", new Dictionary<string, string>
            {
                ["Title"] = "TEXT NOT NULL DEFAULT ''",
                ["Audience"] = "TEXT NOT NULL DEFAULT 'All'",
                ["UpdatedAt"] = "TEXT NULL",
                ["AdminId"] = "TEXT NULL",
                ["PostedBy"] = "TEXT NOT NULL DEFAULT 'CCS Admin'"
            });

            await EnsureColumnsAsync(dbContext, connection, "Reservations", new Dictionary<string, string>
            {
                ["ReviewedByAdminId"] = "TEXT NULL",
                ["ReviewedAt"] = "TEXT NULL",
                ["ReviewRemarks"] = "TEXT NULL",
                ["CreatedAt"] = "TEXT NOT NULL DEFAULT '0001-01-01 00:00:00'",
                ["SitInSessionId"] = "INTEGER NULL"
            });

            await EnsureColumnsAsync(dbContext, connection, "SitInSessions", new Dictionary<string, string>
            {
                ["ApprovedByAdminId"] = "TEXT NULL",
                ["ApprovedAt"] = "TEXT NOT NULL DEFAULT '0001-01-01 00:00:00'",
                ["PointsAwarded"] = "INTEGER NOT NULL DEFAULT 0",
                ["Notes"] = "TEXT NULL",
                ["LanguageUsed"] = "TEXT NOT NULL DEFAULT 'Not Specified'" // Add this line
            });

            await EnsureColumnsAsync(dbContext, connection, "RewardPoints", new Dictionary<string, string>
            {
                ["Notes"] = "TEXT NULL",
                ["IsManual"] = "INTEGER NOT NULL DEFAULT 0",
                ["AwardedByAdminId"] = "TEXT NULL",
                ["AwardedAt"] = "TEXT NOT NULL DEFAULT '0001-01-01 00:00:00'"
            });

            await EnsureColumnsAsync(dbContext, connection, "Students", new Dictionary<string, string>
            {
                ["EmergencyContactName"] = "TEXT NOT NULL DEFAULT 'Not set'",
                ["EmergencyContactNumber"] = "TEXT NOT NULL DEFAULT 'Not set'",
                ["CreatedAt"] = "TEXT NOT NULL DEFAULT '0001-01-01 00:00:00'"
            });

            await EnsureColumnsAsync(dbContext, connection, "Feedback", new Dictionary<string, string>
            {
                ["AdminId"] = "TEXT NULL",
                ["CreatedAt"] = "TEXT NOT NULL DEFAULT '0001-01-01 00:00:00'"
            });
        }

        private static async Task EnsureColumnsAsync(
            ApplicationDbContext dbContext,
            System.Data.Common.DbConnection connection,
            string tableName,
            IReadOnlyDictionary<string, string> columns)
        {
            if (!await TableExistsAsync(connection, tableName))
            {
                return;
            }

            var existingColumns = await GetColumnsAsync(connection, tableName);
            foreach (var column in columns)
            {
                if (existingColumns.Contains(column.Key))
                {
                    continue;
                }

                var sql = $"ALTER TABLE {tableName} ADD COLUMN {column.Key} {column.Value}";
                await dbContext.Database.ExecuteSqlRawAsync(sql);
            }
        }

        private static async Task<bool> TableExistsAsync(System.Data.Common.DbConnection connection, string tableName)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' AND name = $name LIMIT 1";

            var parameter = command.CreateParameter();
            parameter.ParameterName = "$name";
            parameter.Value = tableName;
            command.Parameters.Add(parameter);

            var result = await command.ExecuteScalarAsync();
            return result != null && result != DBNull.Value;
        }

        private static async Task<HashSet<string>> GetColumnsAsync(System.Data.Common.DbConnection connection, string tableName)
        {
            var existingColumns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            await using var command = connection.CreateCommand();
            command.CommandText = $"PRAGMA table_info('{tableName}')";

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                existingColumns.Add(reader.GetString(1));
            }

            return existingColumns;
        }
    }
}
