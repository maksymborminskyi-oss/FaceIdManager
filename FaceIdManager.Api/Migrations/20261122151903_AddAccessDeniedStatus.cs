using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FaceIdManager.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddAccessDeniedStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "access_log_status",
                columns: new[] { "id", "description", "name" },
                values: new object[] { (short)5, "Особа ідентифікована, але не має права доступу до цієї точки.", "AccessDenied" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "access_log_status",
                keyColumn: "id",
                keyValue: (short)5);
        }
    }
}
