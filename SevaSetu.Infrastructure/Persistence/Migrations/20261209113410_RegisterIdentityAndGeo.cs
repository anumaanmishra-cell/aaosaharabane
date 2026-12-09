using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SevaSetu.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RegisterIdentityAndGeo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CountryId",
                table: "Hospitals",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DistrictId",
                table: "Hospitals",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Gstin",
                table: "Hospitals",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HouseNumber",
                table: "Hospitals",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LegalName",
                table: "Hospitals",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Line1",
                table: "Hospitals",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Line2",
                table: "Hospitals",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Nearby",
                table: "Hospitals",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Pan",
                table: "Hospitals",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Pincode",
                table: "Hospitals",
                type: "nvarchar(6)",
                maxLength: 6,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SignerAadhaar",
                table: "Hospitals",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StateId",
                table: "Hospitals",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CountryId",
                table: "Families",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DistrictId",
                table: "Families",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HouseNumber",
                table: "Families",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Line1",
                table: "Families",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Line2",
                table: "Families",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Nearby",
                table: "Families",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Pincode",
                table: "Families",
                type: "nvarchar(6)",
                maxLength: 6,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StateId",
                table: "Families",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Aadhaar",
                table: "Elders",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CountryId",
                table: "Elders",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DistrictId",
                table: "Elders",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HouseNumber",
                table: "Elders",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Line1",
                table: "Elders",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Line2",
                table: "Elders",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Nearby",
                table: "Elders",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Pincode",
                table: "Elders",
                type: "nvarchar(6)",
                maxLength: 6,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StateId",
                table: "Elders",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Aadhaar",
                table: "Caregivers",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CountryId",
                table: "Caregivers",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DistrictId",
                table: "Caregivers",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HouseNumber",
                table: "Caregivers",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Line1",
                table: "Caregivers",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Line2",
                table: "Caregivers",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Nearby",
                table: "Caregivers",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Pan",
                table: "Caregivers",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Pincode",
                table: "Caregivers",
                type: "nvarchar(6)",
                maxLength: 6,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StateId",
                table: "Caregivers",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CountryId",
                table: "Agencies",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DistrictId",
                table: "Agencies",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HouseNumber",
                table: "Agencies",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Line1",
                table: "Agencies",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Line2",
                table: "Agencies",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Nearby",
                table: "Agencies",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Pan",
                table: "Agencies",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Pincode",
                table: "Agencies",
                type: "nvarchar(6)",
                maxLength: 6,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SignerAadhaar",
                table: "Agencies",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StateId",
                table: "Agencies",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Countries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Iso2 = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Countries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RegisterRoles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegisterRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "States",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CountryId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Code = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_States", x => x.Id);
                    table.ForeignKey(
                        name: "FK_States_Countries_CountryId",
                        column: x => x.CountryId,
                        principalTable: "Countries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Districts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StateId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Districts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Districts_States_StateId",
                        column: x => x.StateId,
                        principalTable: "States",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Hospitals_CountryId",
                table: "Hospitals",
                column: "CountryId");

            migrationBuilder.CreateIndex(
                name: "IX_Hospitals_DistrictId",
                table: "Hospitals",
                column: "DistrictId");

            migrationBuilder.CreateIndex(
                name: "IX_Hospitals_StateId",
                table: "Hospitals",
                column: "StateId");

            migrationBuilder.CreateIndex(
                name: "IX_Families_CountryId",
                table: "Families",
                column: "CountryId");

            migrationBuilder.CreateIndex(
                name: "IX_Families_DistrictId",
                table: "Families",
                column: "DistrictId");

            migrationBuilder.CreateIndex(
                name: "IX_Families_StateId",
                table: "Families",
                column: "StateId");

            migrationBuilder.CreateIndex(
                name: "IX_Elders_CountryId",
                table: "Elders",
                column: "CountryId");

            migrationBuilder.CreateIndex(
                name: "IX_Elders_DistrictId",
                table: "Elders",
                column: "DistrictId");

            migrationBuilder.CreateIndex(
                name: "IX_Elders_StateId",
                table: "Elders",
                column: "StateId");

            migrationBuilder.CreateIndex(
                name: "IX_Caregivers_CountryId",
                table: "Caregivers",
                column: "CountryId");

            migrationBuilder.CreateIndex(
                name: "IX_Caregivers_DistrictId",
                table: "Caregivers",
                column: "DistrictId");

            migrationBuilder.CreateIndex(
                name: "IX_Caregivers_StateId",
                table: "Caregivers",
                column: "StateId");

            migrationBuilder.CreateIndex(
                name: "IX_Agencies_CountryId",
                table: "Agencies",
                column: "CountryId");

            migrationBuilder.CreateIndex(
                name: "IX_Agencies_DistrictId",
                table: "Agencies",
                column: "DistrictId");

            migrationBuilder.CreateIndex(
                name: "IX_Agencies_StateId",
                table: "Agencies",
                column: "StateId");

            migrationBuilder.CreateIndex(
                name: "IX_Countries_Iso2",
                table: "Countries",
                column: "Iso2",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Districts_StateId_Name",
                table: "Districts",
                columns: new[] { "StateId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RegisterRoles_Code",
                table: "RegisterRoles",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_States_CountryId_Name",
                table: "States",
                columns: new[] { "CountryId", "Name" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Agencies_Countries_CountryId",
                table: "Agencies",
                column: "CountryId",
                principalTable: "Countries",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Agencies_Districts_DistrictId",
                table: "Agencies",
                column: "DistrictId",
                principalTable: "Districts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Agencies_States_StateId",
                table: "Agencies",
                column: "StateId",
                principalTable: "States",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Caregivers_Countries_CountryId",
                table: "Caregivers",
                column: "CountryId",
                principalTable: "Countries",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Caregivers_Districts_DistrictId",
                table: "Caregivers",
                column: "DistrictId",
                principalTable: "Districts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Caregivers_States_StateId",
                table: "Caregivers",
                column: "StateId",
                principalTable: "States",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Elders_Countries_CountryId",
                table: "Elders",
                column: "CountryId",
                principalTable: "Countries",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Elders_Districts_DistrictId",
                table: "Elders",
                column: "DistrictId",
                principalTable: "Districts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Elders_States_StateId",
                table: "Elders",
                column: "StateId",
                principalTable: "States",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Families_Countries_CountryId",
                table: "Families",
                column: "CountryId",
                principalTable: "Countries",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Families_Districts_DistrictId",
                table: "Families",
                column: "DistrictId",
                principalTable: "Districts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Families_States_StateId",
                table: "Families",
                column: "StateId",
                principalTable: "States",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Hospitals_Countries_CountryId",
                table: "Hospitals",
                column: "CountryId",
                principalTable: "Countries",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Hospitals_Districts_DistrictId",
                table: "Hospitals",
                column: "DistrictId",
                principalTable: "Districts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Hospitals_States_StateId",
                table: "Hospitals",
                column: "StateId",
                principalTable: "States",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Agencies_Countries_CountryId",
                table: "Agencies");

            migrationBuilder.DropForeignKey(
                name: "FK_Agencies_Districts_DistrictId",
                table: "Agencies");

            migrationBuilder.DropForeignKey(
                name: "FK_Agencies_States_StateId",
                table: "Agencies");

            migrationBuilder.DropForeignKey(
                name: "FK_Caregivers_Countries_CountryId",
                table: "Caregivers");

            migrationBuilder.DropForeignKey(
                name: "FK_Caregivers_Districts_DistrictId",
                table: "Caregivers");

            migrationBuilder.DropForeignKey(
                name: "FK_Caregivers_States_StateId",
                table: "Caregivers");

            migrationBuilder.DropForeignKey(
                name: "FK_Elders_Countries_CountryId",
                table: "Elders");

            migrationBuilder.DropForeignKey(
                name: "FK_Elders_Districts_DistrictId",
                table: "Elders");

            migrationBuilder.DropForeignKey(
                name: "FK_Elders_States_StateId",
                table: "Elders");

            migrationBuilder.DropForeignKey(
                name: "FK_Families_Countries_CountryId",
                table: "Families");

            migrationBuilder.DropForeignKey(
                name: "FK_Families_Districts_DistrictId",
                table: "Families");

            migrationBuilder.DropForeignKey(
                name: "FK_Families_States_StateId",
                table: "Families");

            migrationBuilder.DropForeignKey(
                name: "FK_Hospitals_Countries_CountryId",
                table: "Hospitals");

            migrationBuilder.DropForeignKey(
                name: "FK_Hospitals_Districts_DistrictId",
                table: "Hospitals");

            migrationBuilder.DropForeignKey(
                name: "FK_Hospitals_States_StateId",
                table: "Hospitals");

            migrationBuilder.DropTable(
                name: "Districts");

            migrationBuilder.DropTable(
                name: "RegisterRoles");

            migrationBuilder.DropTable(
                name: "States");

            migrationBuilder.DropTable(
                name: "Countries");

            migrationBuilder.DropIndex(
                name: "IX_Hospitals_CountryId",
                table: "Hospitals");

            migrationBuilder.DropIndex(
                name: "IX_Hospitals_DistrictId",
                table: "Hospitals");

            migrationBuilder.DropIndex(
                name: "IX_Hospitals_StateId",
                table: "Hospitals");

            migrationBuilder.DropIndex(
                name: "IX_Families_CountryId",
                table: "Families");

            migrationBuilder.DropIndex(
                name: "IX_Families_DistrictId",
                table: "Families");

            migrationBuilder.DropIndex(
                name: "IX_Families_StateId",
                table: "Families");

            migrationBuilder.DropIndex(
                name: "IX_Elders_CountryId",
                table: "Elders");

            migrationBuilder.DropIndex(
                name: "IX_Elders_DistrictId",
                table: "Elders");

            migrationBuilder.DropIndex(
                name: "IX_Elders_StateId",
                table: "Elders");

            migrationBuilder.DropIndex(
                name: "IX_Caregivers_CountryId",
                table: "Caregivers");

            migrationBuilder.DropIndex(
                name: "IX_Caregivers_DistrictId",
                table: "Caregivers");

            migrationBuilder.DropIndex(
                name: "IX_Caregivers_StateId",
                table: "Caregivers");

            migrationBuilder.DropIndex(
                name: "IX_Agencies_CountryId",
                table: "Agencies");

            migrationBuilder.DropIndex(
                name: "IX_Agencies_DistrictId",
                table: "Agencies");

            migrationBuilder.DropIndex(
                name: "IX_Agencies_StateId",
                table: "Agencies");

            migrationBuilder.DropColumn(
                name: "CountryId",
                table: "Hospitals");

            migrationBuilder.DropColumn(
                name: "DistrictId",
                table: "Hospitals");

            migrationBuilder.DropColumn(
                name: "Gstin",
                table: "Hospitals");

            migrationBuilder.DropColumn(
                name: "HouseNumber",
                table: "Hospitals");

            migrationBuilder.DropColumn(
                name: "LegalName",
                table: "Hospitals");

            migrationBuilder.DropColumn(
                name: "Line1",
                table: "Hospitals");

            migrationBuilder.DropColumn(
                name: "Line2",
                table: "Hospitals");

            migrationBuilder.DropColumn(
                name: "Nearby",
                table: "Hospitals");

            migrationBuilder.DropColumn(
                name: "Pan",
                table: "Hospitals");

            migrationBuilder.DropColumn(
                name: "Pincode",
                table: "Hospitals");

            migrationBuilder.DropColumn(
                name: "SignerAadhaar",
                table: "Hospitals");

            migrationBuilder.DropColumn(
                name: "StateId",
                table: "Hospitals");

            migrationBuilder.DropColumn(
                name: "CountryId",
                table: "Families");

            migrationBuilder.DropColumn(
                name: "DistrictId",
                table: "Families");

            migrationBuilder.DropColumn(
                name: "HouseNumber",
                table: "Families");

            migrationBuilder.DropColumn(
                name: "Line1",
                table: "Families");

            migrationBuilder.DropColumn(
                name: "Line2",
                table: "Families");

            migrationBuilder.DropColumn(
                name: "Nearby",
                table: "Families");

            migrationBuilder.DropColumn(
                name: "Pincode",
                table: "Families");

            migrationBuilder.DropColumn(
                name: "StateId",
                table: "Families");

            migrationBuilder.DropColumn(
                name: "Aadhaar",
                table: "Elders");

            migrationBuilder.DropColumn(
                name: "CountryId",
                table: "Elders");

            migrationBuilder.DropColumn(
                name: "DistrictId",
                table: "Elders");

            migrationBuilder.DropColumn(
                name: "HouseNumber",
                table: "Elders");

            migrationBuilder.DropColumn(
                name: "Line1",
                table: "Elders");

            migrationBuilder.DropColumn(
                name: "Line2",
                table: "Elders");

            migrationBuilder.DropColumn(
                name: "Nearby",
                table: "Elders");

            migrationBuilder.DropColumn(
                name: "Pincode",
                table: "Elders");

            migrationBuilder.DropColumn(
                name: "StateId",
                table: "Elders");

            migrationBuilder.DropColumn(
                name: "Aadhaar",
                table: "Caregivers");

            migrationBuilder.DropColumn(
                name: "CountryId",
                table: "Caregivers");

            migrationBuilder.DropColumn(
                name: "DistrictId",
                table: "Caregivers");

            migrationBuilder.DropColumn(
                name: "HouseNumber",
                table: "Caregivers");

            migrationBuilder.DropColumn(
                name: "Line1",
                table: "Caregivers");

            migrationBuilder.DropColumn(
                name: "Line2",
                table: "Caregivers");

            migrationBuilder.DropColumn(
                name: "Nearby",
                table: "Caregivers");

            migrationBuilder.DropColumn(
                name: "Pan",
                table: "Caregivers");

            migrationBuilder.DropColumn(
                name: "Pincode",
                table: "Caregivers");

            migrationBuilder.DropColumn(
                name: "StateId",
                table: "Caregivers");

            migrationBuilder.DropColumn(
                name: "CountryId",
                table: "Agencies");

            migrationBuilder.DropColumn(
                name: "DistrictId",
                table: "Agencies");

            migrationBuilder.DropColumn(
                name: "HouseNumber",
                table: "Agencies");

            migrationBuilder.DropColumn(
                name: "Line1",
                table: "Agencies");

            migrationBuilder.DropColumn(
                name: "Line2",
                table: "Agencies");

            migrationBuilder.DropColumn(
                name: "Nearby",
                table: "Agencies");

            migrationBuilder.DropColumn(
                name: "Pan",
                table: "Agencies");

            migrationBuilder.DropColumn(
                name: "Pincode",
                table: "Agencies");

            migrationBuilder.DropColumn(
                name: "SignerAadhaar",
                table: "Agencies");

            migrationBuilder.DropColumn(
                name: "StateId",
                table: "Agencies");
        }
    }
}
