using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace FaceIdManager.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddBuildingsAndBuildingModels : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_access_point_name",
                table: "access_point");

            migrationBuilder.AddColumn<long>(
                name: "building_id",
                table: "access_point",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "code",
                table: "access_point",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "model_node_name",
                table: "access_point",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "building",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    location = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_building", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "building_model",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    building_id = table.Column<long>(type: "bigint", nullable: false),
                    file_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    file_path = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    file_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    uploaded_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_building_model", x => x.id);
                    table.ForeignKey(
                        name: "FK_building_model_building_building_id",
                        column: x => x.building_id,
                        principalTable: "building",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_access_point_building_id_code",
                table: "access_point",
                columns: new[] { "building_id", "code" },
                unique: true,
                filter: "\"code\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_access_point_building_id_name",
                table: "access_point",
                columns: new[] { "building_id", "name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_building_code",
                table: "building",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_building_model_building_id",
                table: "building_model",
                column: "building_id",
                unique: true,
                filter: "\"is_active\" = TRUE");

            migrationBuilder.CreateIndex(
                name: "IX_building_model_building_id_file_hash",
                table: "building_model",
                columns: new[] { "building_id", "file_hash" });

            migrationBuilder.AddForeignKey(
                name: "FK_access_point_building_building_id",
                table: "access_point",
                column: "building_id",
                principalTable: "building",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_access_point_building_building_id",
                table: "access_point");

            migrationBuilder.DropTable(
                name: "building_model");

            migrationBuilder.DropTable(
                name: "building");

            migrationBuilder.DropIndex(
                name: "IX_access_point_building_id_code",
                table: "access_point");

            migrationBuilder.DropIndex(
                name: "IX_access_point_building_id_name",
                table: "access_point");

            migrationBuilder.DropColumn(
                name: "building_id",
                table: "access_point");

            migrationBuilder.DropColumn(
                name: "code",
                table: "access_point");

            migrationBuilder.DropColumn(
                name: "model_node_name",
                table: "access_point");

            migrationBuilder.CreateIndex(
                name: "IX_access_point_name",
                table: "access_point",
                column: "name",
                unique: true);
        }
    }
}
