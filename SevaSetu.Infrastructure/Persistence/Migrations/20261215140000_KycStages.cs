using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SevaSetu.Infrastructure.Persistence;

#nullable disable

namespace SevaSetu.Infrastructure.Persistence.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261215140000_KycStages")]
    public class KycStages : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CouncilCompletedAt",
                table: "Caregivers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsFresher",
                table: "Caregivers",
                type: "bit",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE c
                SET CouncilCompletedAt = SYSUTCDATETIME()
                FROM Caregivers c
                WHERE c.CouncilName IS NOT NULL AND LTRIM(RTRIM(c.CouncilName)) <> ''
                  AND c.CouncilNumber IS NOT NULL AND LTRIM(RTRIM(c.CouncilNumber)) <> ''
                  AND c.CouncilExpiry >= CAST(SYSUTCDATETIME() AS date)
                  AND EXISTS (
                    SELECT 1 FROM KycDocuments d
                    WHERE d.CaregiverId = c.Id AND d.Kind = N'Certificate')
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "CouncilCompletedAt", table: "Caregivers");
            migrationBuilder.DropColumn(name: "IsFresher", table: "Caregivers");
        }
    }
}
