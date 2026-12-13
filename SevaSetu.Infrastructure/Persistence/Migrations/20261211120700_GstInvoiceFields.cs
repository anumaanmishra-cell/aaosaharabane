using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SevaSetu.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GstInvoiceFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "InterState",
                table: "Agencies",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "InvoicePrefix",
                table: "Agencies",
                type: "nvarchar(8)",
                maxLength: 8,
                nullable: false,
                defaultValue: "SS");

            migrationBuilder.AddColumn<int>(
                name: "PlaceOfSupplyStateId",
                table: "Agencies",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "InterState",
                table: "Caregivers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "InvoicePrefix",
                table: "Caregivers",
                type: "nvarchar(8)",
                maxLength: 8,
                nullable: false,
                defaultValue: "SS");

            migrationBuilder.AddColumn<int>(
                name: "PlaceOfSupplyStateId",
                table: "Caregivers",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "InterStateSnapshot",
                table: "Invoices",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PanSnapshot",
                table: "Invoices",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PlaceOfSupplySnapshot",
                table: "Invoices",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "InterState", table: "Agencies");
            migrationBuilder.DropColumn(name: "InvoicePrefix", table: "Agencies");
            migrationBuilder.DropColumn(name: "PlaceOfSupplyStateId", table: "Agencies");
            migrationBuilder.DropColumn(name: "InterState", table: "Caregivers");
            migrationBuilder.DropColumn(name: "InvoicePrefix", table: "Caregivers");
            migrationBuilder.DropColumn(name: "PlaceOfSupplyStateId", table: "Caregivers");
            migrationBuilder.DropColumn(name: "InterStateSnapshot", table: "Invoices");
            migrationBuilder.DropColumn(name: "PanSnapshot", table: "Invoices");
            migrationBuilder.DropColumn(name: "PlaceOfSupplySnapshot", table: "Invoices");
        }
    }
}
