using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CapturaSaude.CatalogoPlanos.Infra.Migrations
{
    /// <inheritdoc />
    public partial class RedeCredenciadaGeocodingCascata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FonteGeocoding",
                table: "Redes",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<bool>(
                name: "RevisaoManual",
                table: "Redes",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "ScoreGeocoding",
                table: "Redes",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Redes_RevisaoManual",
                table: "Redes",
                column: "RevisaoManual");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Redes_RevisaoManual",
                table: "Redes");

            migrationBuilder.DropColumn(
                name: "FonteGeocoding",
                table: "Redes");

            migrationBuilder.DropColumn(
                name: "RevisaoManual",
                table: "Redes");

            migrationBuilder.DropColumn(
                name: "ScoreGeocoding",
                table: "Redes");
        }
    }
}
