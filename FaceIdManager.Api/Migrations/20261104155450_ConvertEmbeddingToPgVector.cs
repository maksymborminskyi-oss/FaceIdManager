using Microsoft.EntityFrameworkCore.Migrations;
using Pgvector;

#nullable disable

namespace FaceIdManager.Api.Migrations
{
    /// <inheritdoc />
    public partial class ConvertEmbeddingToPgVector : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Vector>(
                name: "embedding",
                table: "face_embedding",
                type: "vector(512)",
                nullable: false,
                oldClrType: typeof(double[]),
                oldType: "double precision[]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<double[]>(
                name: "embedding",
                table: "face_embedding",
                type: "double precision[]",
                nullable: false,
                oldClrType: typeof(Vector),
                oldType: "vector(512)");
        }
    }
}
