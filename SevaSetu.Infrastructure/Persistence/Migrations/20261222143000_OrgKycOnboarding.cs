using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SevaSetu.Infrastructure.Persistence;

#nullable disable

namespace SevaSetu.Infrastructure.Persistence.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261222143000_OrgKycOnboarding")]
    public class OrgKycOnboarding : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            AddOrgColumns(migrationBuilder, "Agencies");
            AddOrgColumns(migrationBuilder, "Hospitals");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            DropOrgColumns(migrationBuilder, "Agencies");
            DropOrgColumns(migrationBuilder, "Hospitals");
        }

        static void AddOrgColumns(MigrationBuilder migrationBuilder, string table)
        {
            migrationBuilder.AddColumn<string>(name: "EntityType", table: table, type: "nvarchar(40)", maxLength: 40, nullable: true);
            migrationBuilder.AddColumn<string>(name: "AuthorisedPersonName", table: table, type: "nvarchar(120)", maxLength: 120, nullable: true);
            migrationBuilder.AddColumn<string>(name: "AuthorisedPersonDesignation", table: table, type: "nvarchar(80)", maxLength: 80, nullable: true);
            migrationBuilder.AddColumn<string>(name: "AuthorisedPersonMobile", table: table, type: "nvarchar(20)", maxLength: 20, nullable: true);
            migrationBuilder.AddColumn<string>(name: "AuthorisedPersonEmail", table: table, type: "nvarchar(120)", maxLength: 120, nullable: true);
            migrationBuilder.AddColumn<DateTime>(name: "ClinicalLicenceExpiry", table: table, type: "datetime2", nullable: true);
            migrationBuilder.AddColumn<DateTime>(name: "ServicesSavedAt", table: table, type: "datetime2", nullable: true);
            migrationBuilder.AddColumn<DateTime>(name: "SubmittedAt", table: table, type: "datetime2", nullable: true);
        }

        static void DropOrgColumns(MigrationBuilder migrationBuilder, string table)
        {
            migrationBuilder.DropColumn(name: "EntityType", table: table);
            migrationBuilder.DropColumn(name: "AuthorisedPersonName", table: table);
            migrationBuilder.DropColumn(name: "AuthorisedPersonDesignation", table: table);
            migrationBuilder.DropColumn(name: "AuthorisedPersonMobile", table: table);
            migrationBuilder.DropColumn(name: "AuthorisedPersonEmail", table: table);
            migrationBuilder.DropColumn(name: "ClinicalLicenceExpiry", table: table);
            migrationBuilder.DropColumn(name: "ServicesSavedAt", table: table);
            migrationBuilder.DropColumn(name: "SubmittedAt", table: table);
        }
    }
}
