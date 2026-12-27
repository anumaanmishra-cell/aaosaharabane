using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SevaSetu.Infrastructure.Persistence;

#nullable disable

namespace SevaSetu.Infrastructure.Persistence.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261227120000_ComplianceSlices")]
    public class ComplianceSlices : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(name: "ManpowerLicence", table: "Agencies", type: "nvarchar(80)", maxLength: 80, nullable: true);
            migrationBuilder.AddColumn<string>(name: "SlaNote", table: "Agencies", type: "nvarchar(400)", maxLength: 400, nullable: true);
            migrationBuilder.AddColumn<bool>(name: "Suspended", table: "Agencies", type: "bit", nullable: false, defaultValue: false);
            migrationBuilder.AddColumn<string>(name: "ManpowerLicence", table: "Hospitals", type: "nvarchar(80)", maxLength: 80, nullable: true);
            migrationBuilder.AddColumn<string>(name: "SlaNote", table: "Hospitals", type: "nvarchar(400)", maxLength: 400, nullable: true);
            migrationBuilder.AddColumn<bool>(name: "Suspended", table: "Hospitals", type: "bit", nullable: false, defaultValue: false);

            migrationBuilder.AddColumn<string>(name: "DoctorName", table: "HospitalPackets", type: "nvarchar(120)", maxLength: 120, nullable: true);
            migrationBuilder.AddColumn<string>(name: "DoctorRegNo", table: "HospitalPackets", type: "nvarchar(40)", maxLength: 40, nullable: true);
            migrationBuilder.AddColumn<string>(name: "RedFlagNotes", table: "HospitalPackets", type: "nvarchar(500)", maxLength: 500, nullable: true);
            migrationBuilder.AddColumn<string>(name: "DischargeFileKey", table: "HospitalPackets", type: "nvarchar(80)", maxLength: 80, nullable: true);
            migrationBuilder.AddColumn<string>(name: "DischargeContentType", table: "HospitalPackets", type: "nvarchar(80)", maxLength: 80, nullable: true);

            migrationBuilder.AddColumn<string>(name: "HandoverNote", table: "Visits", type: "nvarchar(500)", maxLength: 500, nullable: true);
            migrationBuilder.AddColumn<string>(name: "AuthorUserId", table: "VitalLogs", type: "nvarchar(450)", maxLength: 450, nullable: true);
            migrationBuilder.AddColumn<DateTime>(name: "RecordedAt", table: "VitalLogs", type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()");
            migrationBuilder.AddColumn<string>(name: "AuthorUserId", table: "MarLines", type: "nvarchar(450)", maxLength: 450, nullable: true);
            migrationBuilder.AddColumn<DateTime>(name: "RecordedAt", table: "MarLines", type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()");
            migrationBuilder.AddColumn<bool>(name: "TakenByElder", table: "MarLines", type: "bit", nullable: false, defaultValue: false);
            migrationBuilder.AddColumn<string>(name: "AuthorUserId", table: "Incidents", type: "nvarchar(450)", maxLength: 450, nullable: true);
            migrationBuilder.AddColumn<string>(name: "Ip", table: "AuditEvents", type: "nvarchar(64)", maxLength: 64, nullable: true);

            migrationBuilder.CreateTable(
                name: "WoundNotes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                    EpisodeId = table.Column<int>(type: "int", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    AuthorUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WoundNotes", x => x.Id);
                    table.ForeignKey("FK_WoundNotes_Episodes_EpisodeId", x => x.EpisodeId, "Episodes", "Id", onDelete: ReferentialAction.Restrict);
                });
            migrationBuilder.CreateIndex(name: "IX_WoundNotes_EpisodeId", table: "WoundNotes", column: "EpisodeId");

            migrationBuilder.CreateTable(
                name: "FamilyNotices",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                    FamilyId = table.Column<int>(type: "int", nullable: false),
                    Message = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FamilyNotices", x => x.Id);
                    table.ForeignKey("FK_FamilyNotices_Families_FamilyId", x => x.FamilyId, "Families", "Id", onDelete: ReferentialAction.Restrict);
                });
            migrationBuilder.CreateIndex(name: "IX_FamilyNotices_FamilyId", table: "FamilyNotices", column: "FamilyId");

            migrationBuilder.CreateTable(
                name: "DeskTickets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Detail = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    OpenedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AcknowledgedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ClosedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table => table.PrimaryKey("PK_DeskTickets", x => x.Id));

            migrationBuilder.CreateTable(
                name: "AdminOtps",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CodeHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Used = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_AdminOtps", x => x.Id));
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "WoundNotes");
            migrationBuilder.DropTable(name: "FamilyNotices");
            migrationBuilder.DropTable(name: "DeskTickets");
            migrationBuilder.DropTable(name: "AdminOtps");
        }
    }
}
