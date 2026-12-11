using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace LeavePolicy.Grpc.Data.Migrations
{
    /// <inheritdoc />
    public partial class LeaveTypesAndWorkWeekAsData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Entitlements",
                type: "INTEGER",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsPaid",
                table: "Entitlements",
                type: "INTEGER",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "SortOrder",
                table: "Entitlements",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "WeekendDays",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Day = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeekendDays", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WeekendDays_Day",
                table: "WeekendDays",
                column: "Day",
                unique: true);

            // Existing installs only: give the old rows correct values (a fresh database has no rows here;
            // its seeder fills the tables from seed/reference/*.json).
            migrationBuilder.Sql("UPDATE Entitlements SET IsPaid = 0 WHERE LeaveType = 'Unpaid'; UPDATE Entitlements SET SortOrder = Id;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WeekendDays");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Entitlements");

            migrationBuilder.DropColumn(
                name: "IsPaid",
                table: "Entitlements");

            migrationBuilder.DropColumn(
                name: "SortOrder",
                table: "Entitlements");

        }
    }
}
