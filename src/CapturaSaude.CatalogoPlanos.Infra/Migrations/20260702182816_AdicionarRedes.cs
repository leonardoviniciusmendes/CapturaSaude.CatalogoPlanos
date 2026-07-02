using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CapturaSaude.CatalogoPlanos.Infra.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarRedes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AdministradoraId",
                table: "Operadoras",
                type: "char(36)",
                nullable: true,
                collation: "ascii_general_ci");

            migrationBuilder.AddColumn<Guid>(
                name: "EntidadeId",
                table: "Operadoras",
                type: "char(36)",
                nullable: true,
                collation: "ascii_general_ci");

            migrationBuilder.AddColumn<Guid>(
                name: "ProfissaoId",
                table: "Operadoras",
                type: "char(36)",
                nullable: true,
                collation: "ascii_general_ci");

            migrationBuilder.CreateTable(
                name: "Administradoras",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    Nome = table.Column<string>(type: "longtext", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Administradoras", x => x.Id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Entidades",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    Nome = table.Column<string>(type: "longtext", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Entidades", x => x.Id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Profissoes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    Nome = table.Column<string>(type: "longtext", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Profissoes", x => x.Id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_Operadoras_AdministradoraId",
                table: "Operadoras",
                column: "AdministradoraId");

            migrationBuilder.CreateIndex(
                name: "IX_Operadoras_EntidadeId",
                table: "Operadoras",
                column: "EntidadeId");

            migrationBuilder.CreateIndex(
                name: "IX_Operadoras_ProfissaoId",
                table: "Operadoras",
                column: "ProfissaoId");

            migrationBuilder.AddForeignKey(
                name: "FK_Operadoras_Administradoras_AdministradoraId",
                table: "Operadoras",
                column: "AdministradoraId",
                principalTable: "Administradoras",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Operadoras_Entidades_EntidadeId",
                table: "Operadoras",
                column: "EntidadeId",
                principalTable: "Entidades",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Operadoras_Profissoes_ProfissaoId",
                table: "Operadoras",
                column: "ProfissaoId",
                principalTable: "Profissoes",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Operadoras_Administradoras_AdministradoraId",
                table: "Operadoras");

            migrationBuilder.DropForeignKey(
                name: "FK_Operadoras_Entidades_EntidadeId",
                table: "Operadoras");

            migrationBuilder.DropForeignKey(
                name: "FK_Operadoras_Profissoes_ProfissaoId",
                table: "Operadoras");

            migrationBuilder.DropTable(
                name: "Administradoras");

            migrationBuilder.DropTable(
                name: "Entidades");

            migrationBuilder.DropTable(
                name: "Profissoes");

            migrationBuilder.DropIndex(
                name: "IX_Operadoras_AdministradoraId",
                table: "Operadoras");

            migrationBuilder.DropIndex(
                name: "IX_Operadoras_EntidadeId",
                table: "Operadoras");

            migrationBuilder.DropIndex(
                name: "IX_Operadoras_ProfissaoId",
                table: "Operadoras");

            migrationBuilder.DropColumn(
                name: "AdministradoraId",
                table: "Operadoras");

            migrationBuilder.DropColumn(
                name: "EntidadeId",
                table: "Operadoras");

            migrationBuilder.DropColumn(
                name: "ProfissaoId",
                table: "Operadoras");
        }
    }
}
