using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Payroll.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddReimbursements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "Reimbursements",
                table: "Payslips",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Reimbursements",
                table: "Payslips");
        }
    }
}
