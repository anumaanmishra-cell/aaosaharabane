using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SevaSetu.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LaunchCompliance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(name: "AcceptedTermsAt", table: "AspNetUsers", type: "datetime2", nullable: true);
            migrationBuilder.AddColumn<bool>(name: "ConsentHealthRecords", table: "AspNetUsers", type: "bit", nullable: false, defaultValue: false);
            migrationBuilder.AddColumn<DateTime>(name: "DeletionRequestedAt", table: "AspNetUsers", type: "datetime2", nullable: true);

            migrationBuilder.AddColumn<bool>(name: "AadhaarConsent", table: "Caregivers", type: "bit", nullable: false, defaultValue: false);
            migrationBuilder.AddColumn<int>(name: "IdKind", table: "Caregivers", type: "int", nullable: false, defaultValue: 0);
            migrationBuilder.AddColumn<string>(name: "AltIdNumber", table: "Caregivers", type: "nvarchar(max)", nullable: true);
            migrationBuilder.AddColumn<string>(name: "CouncilNumber", table: "Caregivers", type: "nvarchar(max)", nullable: true);
            migrationBuilder.AddColumn<DateTime>(name: "CouncilExpiry", table: "Caregivers", type: "datetime2", nullable: true);

            migrationBuilder.AddColumn<int>(name: "KycStatus", table: "Agencies", type: "int", nullable: false, defaultValue: 0);
            migrationBuilder.AddColumn<string>(name: "KycReason", table: "Agencies", type: "nvarchar(max)", nullable: true);
            migrationBuilder.AddColumn<string>(name: "Cin", table: "Agencies", type: "nvarchar(max)", nullable: true);
            migrationBuilder.AddColumn<bool>(name: "ClaimsClinicalNursing", table: "Agencies", type: "bit", nullable: false, defaultValue: false);

            migrationBuilder.AddColumn<int>(name: "KycStatus", table: "Hospitals", type: "int", nullable: false, defaultValue: 0);
            migrationBuilder.AddColumn<string>(name: "KycReason", table: "Hospitals", type: "nvarchar(max)", nullable: true);
            migrationBuilder.AddColumn<string>(name: "Cin", table: "Hospitals", type: "nvarchar(max)", nullable: true);
            migrationBuilder.AddColumn<bool>(name: "ClaimsClinicalNursing", table: "Hospitals", type: "bit", nullable: false, defaultValue: false);

            migrationBuilder.Sql(@"
UPDATE Caregivers SET Aadhaar = RIGHT(Aadhaar, 4) WHERE Aadhaar IS NOT NULL AND LEN(Aadhaar) = 12;
UPDATE Elders SET Aadhaar = RIGHT(Aadhaar, 4) WHERE Aadhaar IS NOT NULL AND LEN(Aadhaar) = 12;
UPDATE Agencies SET SignerAadhaar = RIGHT(SignerAadhaar, 4) WHERE SignerAadhaar IS NOT NULL AND LEN(SignerAadhaar) = 12;
UPDATE Hospitals SET SignerAadhaar = RIGHT(SignerAadhaar, 4) WHERE SignerAadhaar IS NOT NULL AND LEN(SignerAadhaar) = 12;
");

            migrationBuilder.CreateTable(
                name: "OrgDocuments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                    AgencyId = table.Column<int>(type: "int", nullable: true),
                    HospitalOrgId = table.Column<int>(type: "int", nullable: true),
                    Kind = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Label = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    BlobKey = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContentType = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrgDocuments", x => x.Id);
                    table.ForeignKey(name: "FK_OrgDocuments_Agencies_AgencyId", column: x => x.AgencyId, principalTable: "Agencies", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(name: "FK_OrgDocuments_Hospitals_HospitalOrgId", column: x => x.HospitalOrgId, principalTable: "Hospitals", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HospitalElderShares",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                    HospitalOrgId = table.Column<int>(type: "int", nullable: false),
                    ElderId = table.Column<int>(type: "int", nullable: false),
                    ConsentedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HospitalElderShares", x => x.Id);
                    table.ForeignKey(name: "FK_HospitalElderShares_Hospitals_HospitalOrgId", column: x => x.HospitalOrgId, principalTable: "Hospitals", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(name: "FK_HospitalElderShares_Elders_ElderId", column: x => x.ElderId, principalTable: "Elders", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DataAccessLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Action = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Detail = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_DataAccessLogs", x => x.Id));

            migrationBuilder.CreateIndex(name: "IX_OrgDocuments_AgencyId", table: "OrgDocuments", column: "AgencyId");
            migrationBuilder.CreateIndex(name: "IX_OrgDocuments_HospitalOrgId", table: "OrgDocuments", column: "HospitalOrgId");
            migrationBuilder.CreateIndex(name: "IX_HospitalElderShares_HospitalOrgId_ElderId", table: "HospitalElderShares", columns: new[] { "HospitalOrgId", "ElderId" }, unique: true);
            migrationBuilder.CreateIndex(name: "IX_HospitalElderShares_ElderId", table: "HospitalElderShares", column: "ElderId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable("DataAccessLogs");
            migrationBuilder.DropTable("HospitalElderShares");
            migrationBuilder.DropTable("OrgDocuments");
            migrationBuilder.DropColumn(name: "AcceptedTermsAt", table: "AspNetUsers");
            migrationBuilder.DropColumn(name: "ConsentHealthRecords", table: "AspNetUsers");
            migrationBuilder.DropColumn(name: "DeletionRequestedAt", table: "AspNetUsers");
            migrationBuilder.DropColumn(name: "AadhaarConsent", table: "Caregivers");
            migrationBuilder.DropColumn(name: "IdKind", table: "Caregivers");
            migrationBuilder.DropColumn(name: "AltIdNumber", table: "Caregivers");
            migrationBuilder.DropColumn(name: "CouncilNumber", table: "Caregivers");
            migrationBuilder.DropColumn(name: "CouncilExpiry", table: "Caregivers");
            migrationBuilder.DropColumn(name: "KycStatus", table: "Agencies");
            migrationBuilder.DropColumn(name: "KycReason", table: "Agencies");
            migrationBuilder.DropColumn(name: "Cin", table: "Agencies");
            migrationBuilder.DropColumn(name: "ClaimsClinicalNursing", table: "Agencies");
            migrationBuilder.DropColumn(name: "KycStatus", table: "Hospitals");
            migrationBuilder.DropColumn(name: "KycReason", table: "Hospitals");
            migrationBuilder.DropColumn(name: "Cin", table: "Hospitals");
            migrationBuilder.DropColumn(name: "ClaimsClinicalNursing", table: "Hospitals");
        }
    }
}
