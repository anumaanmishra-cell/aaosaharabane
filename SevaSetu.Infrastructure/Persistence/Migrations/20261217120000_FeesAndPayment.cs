using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SevaSetu.Infrastructure.Persistence;

#nullable disable

namespace SevaSetu.Infrastructure.Persistence.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261217120000_FeesAndPayment")]
    public class FeesAndPayment : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(name: "UpiId", table: "Caregivers", type: "nvarchar(100)", maxLength: 100, nullable: true);
            migrationBuilder.AddColumn<string>(name: "PayeeName", table: "Caregivers", type: "nvarchar(120)", maxLength: 120, nullable: true);
            migrationBuilder.AddColumn<string>(name: "PaymentNote", table: "Caregivers", type: "nvarchar(240)", maxLength: 240, nullable: true);
            migrationBuilder.AddColumn<string>(name: "PaymentQrKey", table: "Caregivers", type: "nvarchar(80)", maxLength: 80, nullable: true);
            migrationBuilder.AddColumn<string>(name: "PaymentQrContentType", table: "Caregivers", type: "nvarchar(max)", nullable: true);

            migrationBuilder.AddColumn<decimal>(name: "StaffCutPercent", table: "Agencies", type: "decimal(5,2)", precision: 5, scale: 2, nullable: false, defaultValue: 20m);
            migrationBuilder.AddColumn<string>(name: "UpiId", table: "Agencies", type: "nvarchar(100)", maxLength: 100, nullable: true);
            migrationBuilder.AddColumn<string>(name: "PayeeName", table: "Agencies", type: "nvarchar(120)", maxLength: 120, nullable: true);
            migrationBuilder.AddColumn<string>(name: "PaymentNote", table: "Agencies", type: "nvarchar(240)", maxLength: 240, nullable: true);
            migrationBuilder.AddColumn<string>(name: "PaymentQrKey", table: "Agencies", type: "nvarchar(80)", maxLength: 80, nullable: true);
            migrationBuilder.AddColumn<string>(name: "PaymentQrContentType", table: "Agencies", type: "nvarchar(max)", nullable: true);

            migrationBuilder.AddColumn<string>(name: "Address", table: "Hospitals", type: "nvarchar(max)", nullable: true);
            migrationBuilder.AddColumn<string>(name: "Sac", table: "Hospitals", type: "nvarchar(max)", nullable: false, defaultValue: "9993");
            migrationBuilder.AddColumn<decimal>(name: "CgstPercent", table: "Hospitals", type: "decimal(5,2)", precision: 5, scale: 2, nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<decimal>(name: "SgstPercent", table: "Hospitals", type: "decimal(5,2)", precision: 5, scale: 2, nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<decimal>(name: "IgstPercent", table: "Hospitals", type: "decimal(5,2)", precision: 5, scale: 2, nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<bool>(name: "GstEnabled", table: "Hospitals", type: "bit", nullable: false, defaultValue: false);
            migrationBuilder.AddColumn<bool>(name: "InterState", table: "Hospitals", type: "bit", nullable: false, defaultValue: false);
            migrationBuilder.AddColumn<int>(name: "PlaceOfSupplyStateId", table: "Hospitals", type: "int", nullable: true);
            migrationBuilder.AddColumn<string>(name: "InvoicePrefix", table: "Hospitals", type: "nvarchar(8)", maxLength: 8, nullable: false, defaultValue: "SS");
            migrationBuilder.AddColumn<decimal>(name: "StaffCutPercent", table: "Hospitals", type: "decimal(5,2)", precision: 5, scale: 2, nullable: false, defaultValue: 20m);
            migrationBuilder.AddColumn<string>(name: "UpiId", table: "Hospitals", type: "nvarchar(100)", maxLength: 100, nullable: true);
            migrationBuilder.AddColumn<string>(name: "PayeeName", table: "Hospitals", type: "nvarchar(120)", maxLength: 120, nullable: true);
            migrationBuilder.AddColumn<string>(name: "PaymentNote", table: "Hospitals", type: "nvarchar(240)", maxLength: 240, nullable: true);
            migrationBuilder.AddColumn<string>(name: "PaymentQrKey", table: "Hospitals", type: "nvarchar(80)", maxLength: 80, nullable: true);
            migrationBuilder.AddColumn<string>(name: "PaymentQrContentType", table: "Hospitals", type: "nvarchar(max)", nullable: true);

            migrationBuilder.AddColumn<int>(name: "HospitalOrgId", table: "Invoices", type: "int", nullable: true);
            migrationBuilder.AddColumn<int>(name: "SourceInvoiceId", table: "Invoices", type: "int", nullable: true);
            migrationBuilder.AddColumn<int>(name: "ServiceMode", table: "Invoices", type: "int", nullable: false, defaultValue: 0);
            migrationBuilder.AddColumn<decimal>(name: "OrgCutPercent", table: "Invoices", type: "decimal(5,2)", precision: 5, scale: 2, nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<decimal>(name: "OrgCutAmount", table: "Invoices", type: "decimal(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<decimal>(name: "StaffShare", table: "Invoices", type: "decimal(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<decimal>(name: "PlatformFeeAmount", table: "Invoices", type: "decimal(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "UpiId", table: "Caregivers");
            migrationBuilder.DropColumn(name: "PayeeName", table: "Caregivers");
            migrationBuilder.DropColumn(name: "PaymentNote", table: "Caregivers");
            migrationBuilder.DropColumn(name: "PaymentQrKey", table: "Caregivers");
            migrationBuilder.DropColumn(name: "PaymentQrContentType", table: "Caregivers");

            migrationBuilder.DropColumn(name: "StaffCutPercent", table: "Agencies");
            migrationBuilder.DropColumn(name: "UpiId", table: "Agencies");
            migrationBuilder.DropColumn(name: "PayeeName", table: "Agencies");
            migrationBuilder.DropColumn(name: "PaymentNote", table: "Agencies");
            migrationBuilder.DropColumn(name: "PaymentQrKey", table: "Agencies");
            migrationBuilder.DropColumn(name: "PaymentQrContentType", table: "Agencies");

            migrationBuilder.DropColumn(name: "Address", table: "Hospitals");
            migrationBuilder.DropColumn(name: "Sac", table: "Hospitals");
            migrationBuilder.DropColumn(name: "CgstPercent", table: "Hospitals");
            migrationBuilder.DropColumn(name: "SgstPercent", table: "Hospitals");
            migrationBuilder.DropColumn(name: "IgstPercent", table: "Hospitals");
            migrationBuilder.DropColumn(name: "GstEnabled", table: "Hospitals");
            migrationBuilder.DropColumn(name: "InterState", table: "Hospitals");
            migrationBuilder.DropColumn(name: "PlaceOfSupplyStateId", table: "Hospitals");
            migrationBuilder.DropColumn(name: "InvoicePrefix", table: "Hospitals");
            migrationBuilder.DropColumn(name: "StaffCutPercent", table: "Hospitals");
            migrationBuilder.DropColumn(name: "UpiId", table: "Hospitals");
            migrationBuilder.DropColumn(name: "PayeeName", table: "Hospitals");
            migrationBuilder.DropColumn(name: "PaymentNote", table: "Hospitals");
            migrationBuilder.DropColumn(name: "PaymentQrKey", table: "Hospitals");
            migrationBuilder.DropColumn(name: "PaymentQrContentType", table: "Hospitals");

            migrationBuilder.DropColumn(name: "HospitalOrgId", table: "Invoices");
            migrationBuilder.DropColumn(name: "SourceInvoiceId", table: "Invoices");
            migrationBuilder.DropColumn(name: "ServiceMode", table: "Invoices");
            migrationBuilder.DropColumn(name: "OrgCutPercent", table: "Invoices");
            migrationBuilder.DropColumn(name: "OrgCutAmount", table: "Invoices");
            migrationBuilder.DropColumn(name: "StaffShare", table: "Invoices");
            migrationBuilder.DropColumn(name: "PlatformFeeAmount", table: "Invoices");
        }
    }
}
