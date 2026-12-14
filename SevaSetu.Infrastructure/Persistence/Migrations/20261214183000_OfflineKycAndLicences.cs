using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SevaSetu.Infrastructure.Persistence;

#nullable disable

namespace SevaSetu.Infrastructure.Persistence.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261214183000_OfflineKycAndLicences")]
    public class OfflineKycAndLicences : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            AddAadhaarCheck(migrationBuilder, "Caregivers");
            AddAadhaarCheck(migrationBuilder, "Elders");
            AddAadhaarCheck(migrationBuilder, "Agencies");
            AddAadhaarCheck(migrationBuilder, "Hospitals");

            migrationBuilder.AddColumn<string>(name: "CouncilName", table: "Caregivers", type: "nvarchar(max)", nullable: true);
            migrationBuilder.AddColumn<string>(name: "Nuid", table: "Caregivers", type: "nvarchar(max)", nullable: true);

            migrationBuilder.AddColumn<string>(name: "ClinicalLicenceNo", table: "Agencies", type: "nvarchar(max)", nullable: true);
            migrationBuilder.AddColumn<string>(name: "ClinicalLicenceAuthority", table: "Agencies", type: "nvarchar(max)", nullable: true);
            migrationBuilder.AddColumn<string>(name: "ClinicalLicenceNo", table: "Hospitals", type: "nvarchar(max)", nullable: true);
            migrationBuilder.AddColumn<string>(name: "ClinicalLicenceAuthority", table: "Hospitals", type: "nvarchar(max)", nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            DropAadhaarCheck(migrationBuilder, "Caregivers");
            DropAadhaarCheck(migrationBuilder, "Elders");
            DropAadhaarCheck(migrationBuilder, "Agencies");
            DropAadhaarCheck(migrationBuilder, "Hospitals");

            migrationBuilder.DropColumn(name: "CouncilName", table: "Caregivers");
            migrationBuilder.DropColumn(name: "Nuid", table: "Caregivers");
            migrationBuilder.DropColumn(name: "ClinicalLicenceNo", table: "Agencies");
            migrationBuilder.DropColumn(name: "ClinicalLicenceAuthority", table: "Agencies");
            migrationBuilder.DropColumn(name: "ClinicalLicenceNo", table: "Hospitals");
            migrationBuilder.DropColumn(name: "ClinicalLicenceAuthority", table: "Hospitals");
        }

        static void AddAadhaarCheck(MigrationBuilder migrationBuilder, string table)
        {
            migrationBuilder.AddColumn<string>(name: "AadhaarRef", table: table, type: "nvarchar(max)", nullable: true);
            migrationBuilder.AddColumn<string>(name: "AadhaarVerifiedName", table: table, type: "nvarchar(max)", nullable: true);
            migrationBuilder.AddColumn<DateTime>(name: "AadhaarVerifiedAt", table: table, type: "datetime2", nullable: true);
            migrationBuilder.AddColumn<int>(name: "AadhaarSource", table: table, type: "int", nullable: false, defaultValue: 0);
        }

        static void DropAadhaarCheck(MigrationBuilder migrationBuilder, string table)
        {
            migrationBuilder.DropColumn(name: "AadhaarRef", table: table);
            migrationBuilder.DropColumn(name: "AadhaarVerifiedName", table: table);
            migrationBuilder.DropColumn(name: "AadhaarVerifiedAt", table: table);
            migrationBuilder.DropColumn(name: "AadhaarSource", table: table);
        }
    }
}
