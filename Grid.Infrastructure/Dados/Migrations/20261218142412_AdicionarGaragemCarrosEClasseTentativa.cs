using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Grid.Infrastructure.Dados.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarGaragemCarrosEClasseTentativa : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "carro_id",
                table: "tentativas_rota",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "classe_carro",
                table: "tentativas_rota",
                type: "character varying(5)",
                maxLength: 5,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "carros",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    piloto_id = table.Column<Guid>(type: "uuid", nullable: false),
                    marca = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    modelo = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ano = table.Column<int>(type: "integer", nullable: false),
                    tracao = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    potencia_cv = table.Column<int>(type: "integer", nullable: false),
                    peso_kg = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    preparacao = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    relacao_peso_potencia_kg_por_cv = table.Column<decimal>(type: "numeric(8,3)", precision: 8, scale: 3, nullable: false),
                    relacao_potencia_peso_cv_por_ton = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    classe = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false),
                    url_foto = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    principal = table.Column<bool>(type: "boolean", nullable: false),
                    ativo = table.Column<bool>(type: "boolean", nullable: false),
                    criado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    atualizado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_carros", x => x.id);
                    table.ForeignKey(
                        name: "FK_carros_pilotos_piloto_id",
                        column: x => x.piloto_id,
                        principalTable: "pilotos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_tentativas_rota_carro_id",
                table: "tentativas_rota",
                column: "carro_id");

            migrationBuilder.CreateIndex(
                name: "IX_tentativas_rota_rota_id_status_classe_carro_tempo_total",
                table: "tentativas_rota",
                columns: new[] { "rota_id", "status", "classe_carro", "tempo_total" });

            migrationBuilder.CreateIndex(
                name: "IX_carros_classe",
                table: "carros",
                column: "classe");

            migrationBuilder.CreateIndex(
                name: "IX_carros_piloto_id_ativo_principal",
                table: "carros",
                columns: new[] { "piloto_id", "ativo", "principal" });

            migrationBuilder.AddForeignKey(
                name: "FK_tentativas_rota_carros_carro_id",
                table: "tentativas_rota",
                column: "carro_id",
                principalTable: "carros",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_tentativas_rota_carros_carro_id",
                table: "tentativas_rota");

            migrationBuilder.DropTable(
                name: "carros");

            migrationBuilder.DropIndex(
                name: "IX_tentativas_rota_carro_id",
                table: "tentativas_rota");

            migrationBuilder.DropIndex(
                name: "IX_tentativas_rota_rota_id_status_classe_carro_tempo_total",
                table: "tentativas_rota");

            migrationBuilder.DropColumn(
                name: "carro_id",
                table: "tentativas_rota");

            migrationBuilder.DropColumn(
                name: "classe_carro",
                table: "tentativas_rota");
        }
    }
}
