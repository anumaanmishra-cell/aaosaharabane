using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SevaSetu.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OrgStaffAndRatings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "HospitalOrgId",
                table: "Caregivers",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Caregivers_HospitalOrgId",
                table: "Caregivers",
                column: "HospitalOrgId");

            migrationBuilder.AddForeignKey(
                name: "FK_Caregivers_Hospitals_HospitalOrgId",
                table: "Caregivers",
                column: "HospitalOrgId",
                principalTable: "Hospitals",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddColumn<string>(
                name: "RaterRole",
                table: "Ratings",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "Family");

            migrationBuilder.AddColumn<string>(
                name: "RaterUserId",
                table: "Ratings",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(name: "FK_Caregivers_Hospitals_HospitalOrgId", table: "Caregivers");
            migrationBuilder.DropIndex(name: "IX_Caregivers_HospitalOrgId", table: "Caregivers");
            migrationBuilder.DropColumn(name: "HospitalOrgId", table: "Caregivers");
            migrationBuilder.DropColumn(name: "RaterRole", table: "Ratings");
            migrationBuilder.DropColumn(name: "RaterUserId", table: "Ratings");
        }
    }
}
