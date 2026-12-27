using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SevaSetu.Infrastructure.Persistence;

#nullable disable

namespace SevaSetu.Infrastructure.Persistence.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261227180000_CareLogAmendments")]
    public class CareLogAmendments : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(name: "IX_CareLogs_EpisodeId_LogDate", table: "CareLogs");
            migrationBuilder.DropIndex(name: "IX_VitalLogs_EpisodeId_LogDate", table: "VitalLogs");
            migrationBuilder.CreateIndex(name: "IX_CareLogs_EpisodeId_LogDate", table: "CareLogs", columns: new[] { "EpisodeId", "LogDate" });
            migrationBuilder.CreateIndex(name: "IX_VitalLogs_EpisodeId_LogDate", table: "VitalLogs", columns: new[] { "EpisodeId", "LogDate" });
            migrationBuilder.AddColumn<string>(name: "AuthorUserId", table: "CareLogs", type: "nvarchar(450)", maxLength: 450, nullable: true);
            migrationBuilder.AddColumn<DateTime>(name: "RecordedAt", table: "CareLogs", type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "AuthorUserId", table: "CareLogs");
            migrationBuilder.DropColumn(name: "RecordedAt", table: "CareLogs");
            migrationBuilder.DropIndex(name: "IX_CareLogs_EpisodeId_LogDate", table: "CareLogs");
            migrationBuilder.DropIndex(name: "IX_VitalLogs_EpisodeId_LogDate", table: "VitalLogs");
            migrationBuilder.CreateIndex(name: "IX_CareLogs_EpisodeId_LogDate", table: "CareLogs", columns: new[] { "EpisodeId", "LogDate" }, unique: true);
            migrationBuilder.CreateIndex(name: "IX_VitalLogs_EpisodeId_LogDate", table: "VitalLogs", columns: new[] { "EpisodeId", "LogDate" }, unique: true);
        }
    }
}
