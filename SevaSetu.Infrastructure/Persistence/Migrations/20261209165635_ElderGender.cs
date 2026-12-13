using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SevaSetu.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ElderGender : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Gender",
                table: "Elders",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Gender",
                table: "Elders");
        }
    }
}
