using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ALARBA_SITIN_SYSTEM.Migrations
{
    /// <inheritdoc />
    public partial class AddRewardSessionSystem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE "SitInSessions" ADD COLUMN IF NOT EXISTS "HasViolation" INTEGER NOT NULL DEFAULT 0;
                """);
            migrationBuilder.Sql("""
                ALTER TABLE "SitInSessions" ADD COLUMN IF NOT EXISTS "IsRewardEvaluated" INTEGER NOT NULL DEFAULT 0;
                """);
            migrationBuilder.Sql("""
                ALTER TABLE "SitInSessions" ADD COLUMN IF NOT EXISTS "LanguageUsed" TEXT NOT NULL DEFAULT 'Not Specified';
                """);
            migrationBuilder.Sql("""
                ALTER TABLE "SitInSessions" ADD COLUMN IF NOT EXISTS "RewardEvaluatedAt" TEXT NULL;
                """);
            migrationBuilder.Sql("""
                ALTER TABLE "SitInSessions" ADD COLUMN IF NOT EXISTS "ViolationRemarks" TEXT NULL;
                """);
            migrationBuilder.Sql("""
                ALTER TABLE "AspNetUsers" ADD COLUMN IF NOT EXISTS "RewardPoints" INTEGER NOT NULL DEFAULT 0;
                """);
            migrationBuilder.Sql("""
                ALTER TABLE "AspNetUsers" ADD COLUMN IF NOT EXISTS "TotalSessions" INTEGER NOT NULL DEFAULT 30;
                """);
            migrationBuilder.Sql("""
                DROP INDEX IF EXISTS "IX_RewardPoints_SitInSessionId";
                """);
            migrationBuilder.Sql("""
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_RewardPoints_SitInSessionId"
                ON "RewardPoints" ("SitInSessionId")
                WHERE "SitInSessionId" IS NOT NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RewardPoints_SitInSessionId",
                table: "RewardPoints");

            migrationBuilder.DropColumn(
                name: "HasViolation",
                table: "SitInSessions");

            migrationBuilder.DropColumn(
                name: "IsRewardEvaluated",
                table: "SitInSessions");

            migrationBuilder.DropColumn(
                name: "LanguageUsed",
                table: "SitInSessions");

            migrationBuilder.DropColumn(
                name: "RewardEvaluatedAt",
                table: "SitInSessions");

            migrationBuilder.DropColumn(
                name: "ViolationRemarks",
                table: "SitInSessions");

            migrationBuilder.DropColumn(
                name: "RewardPoints",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "TotalSessions",
                table: "AspNetUsers");

            migrationBuilder.CreateIndex(
                name: "IX_RewardPoints_SitInSessionId",
                table: "RewardPoints",
                column: "SitInSessionId");
        }
    }
}
