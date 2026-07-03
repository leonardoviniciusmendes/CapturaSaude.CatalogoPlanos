using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CapturaSaude.CatalogoPlanos.Infra.Migrations
{
    /// <inheritdoc />
    public partial class RedeCredenciadaGeocoding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DataGeocoding",
                table: "Redes",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Endereco",
                table: "Redes",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "GeocodingErro",
                table: "Redes",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<bool>(
                name: "GeocodingProcessado",
                table: "Redes",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "Latitude",
                table: "Redes",
                type: "decimal(10,7)",
                precision: 10,
                scale: 7,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Longitude",
                table: "Redes",
                type: "decimal(10,7)",
                precision: 10,
                scale: 7,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Redes_GeocodingProcessado",
                table: "Redes",
                column: "GeocodingProcessado");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Redes_GeocodingProcessado",
                table: "Redes");

            migrationBuilder.DropColumn(
                name: "DataGeocoding",
                table: "Redes");

            migrationBuilder.DropColumn(
                name: "Endereco",
                table: "Redes");

            migrationBuilder.DropColumn(
                name: "GeocodingErro",
                table: "Redes");

            migrationBuilder.DropColumn(
                name: "GeocodingProcessado",
                table: "Redes");

            migrationBuilder.DropColumn(
                name: "Latitude",
                table: "Redes");

            migrationBuilder.DropColumn(
                name: "Longitude",
                table: "Redes");
        }
    }
}
