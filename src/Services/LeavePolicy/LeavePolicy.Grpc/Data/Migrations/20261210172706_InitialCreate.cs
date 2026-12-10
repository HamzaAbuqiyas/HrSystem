using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace LeavePolicy.Grpc.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Entitlements",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    LeaveType = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    DaysPerYear = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Entitlements", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "Entitlements",
                columns: new[] { "Id", "DaysPerYear", "LeaveType" },
                values: new object[,]
                {
                    { 1, 21, "Annual" },
                    { 2, 14, "Sick" },
                    { 3, 30, "Unpaid" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Entitlements_LeaveType",
                table: "Entitlements",
                column: "LeaveType",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Entitlements");
        }
    }
}
