using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CapturaSaude.CatalogoPlanos.Infra.Migrations
{
    /// <inheritdoc />
    public partial class PlanoDadosCompletosPorAnalise : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "Score",
                table: "Redes",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(65,30)",
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CodigoExterno",
                table: "Redes",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CodigoExterno",
                table: "Planos",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "Preco",
                table: "Faixas",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(65,30)");

            migrationBuilder.AddColumn<Guid>(
                name: "PlanoTabelaId",
                table: "Faixas",
                type: "char(36)",
                nullable: true,
                collation: "ascii_general_ci");

            migrationBuilder.AddColumn<int>(
                name: "Vidas",
                table: "Faixas",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PlanoInformacoes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    PlanoSaudeId = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    Categoria = table.Column<string>(type: "longtext", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Conteudo = table.Column<string>(type: "longtext", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Ordem = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlanoInformacoes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlanoInformacoes_Planos_PlanoSaudeId",
                        column: x => x.PlanoSaudeId,
                        principalTable: "Planos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "PlanoTabelas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    PlanoSaudeId = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    CodigoExterno = table.Column<int>(type: "int", nullable: true),
                    Codigo = table.Column<string>(type: "longtext", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    AcomodacaoNome = table.Column<string>(type: "longtext", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    AcomodacaoSigla = table.Column<string>(type: "longtext", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    FaixaSegurados = table.Column<string>(type: "longtext", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Descricao = table.Column<string>(type: "longtext", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    DataInicial = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    IsAdesao = table.Column<bool>(type: "tinyint(1)", nullable: true),
                    IsPublicada = table.Column<bool>(type: "tinyint(1)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlanoTabelas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlanoTabelas_Planos_PlanoSaudeId",
                        column: x => x.PlanoSaudeId,
                        principalTable: "Planos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_Redes_CodigoExterno",
                table: "Redes",
                column: "CodigoExterno");

            migrationBuilder.CreateIndex(
                name: "IX_Planos_CodigoExterno",
                table: "Planos",
                column: "CodigoExterno");

            migrationBuilder.CreateIndex(
                name: "IX_Faixas_PlanoTabelaId",
                table: "Faixas",
                column: "PlanoTabelaId");

            migrationBuilder.CreateIndex(
                name: "IX_PlanoInformacoes_PlanoSaudeId",
                table: "PlanoInformacoes",
                column: "PlanoSaudeId");

            migrationBuilder.CreateIndex(
                name: "IX_PlanoTabelas_CodigoExterno",
                table: "PlanoTabelas",
                column: "CodigoExterno");

            migrationBuilder.CreateIndex(
                name: "IX_PlanoTabelas_PlanoSaudeId",
                table: "PlanoTabelas",
                column: "PlanoSaudeId");

            migrationBuilder.AddForeignKey(
                name: "FK_Faixas_PlanoTabelas_PlanoTabelaId",
                table: "Faixas",
                column: "PlanoTabelaId",
                principalTable: "PlanoTabelas",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Faixas_PlanoTabelas_PlanoTabelaId",
                table: "Faixas");

            migrationBuilder.DropTable(
                name: "PlanoInformacoes");

            migrationBuilder.DropTable(
                name: "PlanoTabelas");

            migrationBuilder.DropIndex(
                name: "IX_Redes_CodigoExterno",
                table: "Redes");

            migrationBuilder.DropIndex(
                name: "IX_Planos_CodigoExterno",
                table: "Planos");

            migrationBuilder.DropIndex(
                name: "IX_Faixas_PlanoTabelaId",
                table: "Faixas");

            migrationBuilder.DropColumn(
                name: "CodigoExterno",
                table: "Redes");

            migrationBuilder.DropColumn(
                name: "CodigoExterno",
                table: "Planos");

            migrationBuilder.DropColumn(
                name: "PlanoTabelaId",
                table: "Faixas");

            migrationBuilder.DropColumn(
                name: "Vidas",
                table: "Faixas");

            migrationBuilder.AlterColumn<decimal>(
                name: "Score",
                table: "Redes",
                type: "decimal(65,30)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "Preco",
                table: "Faixas",
                type: "decimal(65,30)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldPrecision: 18,
                oldScale: 2);
        }
    }
}
