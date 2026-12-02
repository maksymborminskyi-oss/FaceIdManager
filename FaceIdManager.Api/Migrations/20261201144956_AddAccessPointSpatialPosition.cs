using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FaceIdManager.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddAccessPointSpatialPosition : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "floor_number",
                table: "access_point",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<float>(
                name: "position_x",
                table: "access_point",
                type: "real",
                nullable: false,
                defaultValue: 0f);

            migrationBuilder.AddColumn<float>(
                name: "position_z",
                table: "access_point",
                type: "real",
                nullable: false,
                defaultValue: 0f);

            migrationBuilder.AddColumn<float>(
                name: "rotation_y",
                table: "access_point",
                type: "real",
                nullable: false,
                defaultValue: 0f);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "floor_number",
                table: "access_point");

            migrationBuilder.DropColumn(
                name: "position_x",
                table: "access_point");

            migrationBuilder.DropColumn(
                name: "position_z",
                table: "access_point");

            migrationBuilder.DropColumn(
                name: "rotation_y",
                table: "access_point");
        }
    }
}
