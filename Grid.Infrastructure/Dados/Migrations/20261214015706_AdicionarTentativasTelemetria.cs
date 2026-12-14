using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NetTopologySuite.Geometries;

#nullable disable

namespace Grid.Infrastructure.Dados.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarTentativasTelemetria : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "tentativas_rota",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    rota_id = table.Column<Guid>(type: "uuid", nullable: false),
                    piloto_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    motivo_rejeicao = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    iniciada_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    finalizada_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    tempo_total = table.Column<TimeSpan>(type: "interval", nullable: false),
                    velocidade_media_kmh = table.Column<double>(type: "double precision", nullable: false),
                    velocidade_maxima_kmh = table.Column<double>(type: "double precision", nullable: false),
                    zero_a_cem_segundos = table.Column<double>(type: "double precision", nullable: true),
                    distancia_percorrida_metros = table.Column<double>(type: "double precision", nullable: false),
                    criado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    atualizado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tentativas_rota", x => x.id);
                    table.ForeignKey(
                        name: "FK_tentativas_rota_rotas_rota_id",
                        column: x => x.rota_id,
                        principalTable: "rotas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pontos_telemetria",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tentativa_rota_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sequencia = table.Column<int>(type: "integer", nullable: false),
                    posicao = table.Column<Point>(type: "geography (point, 4326)", nullable: false),
                    velocidade_kmh = table.Column<double>(type: "double precision", nullable: false),
                    direcao_graus = table.Column<double>(type: "double precision", nullable: false),
                    altitude_metros = table.Column<double>(type: "double precision", nullable: true),
                    precisao_horizontal_metros = table.Column<double>(type: "double precision", nullable: true),
                    registrado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    criado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    atualizado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pontos_telemetria", x => x.id);
                    table.ForeignKey(
                        name: "FK_pontos_telemetria_tentativas_rota_tentativa_rota_id",
                        column: x => x.tentativa_rota_id,
                        principalTable: "tentativas_rota",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_pontos_telemetria_posicao",
                table: "pontos_telemetria",
                column: "posicao")
                .Annotation("Npgsql:IndexMethod", "gist");

            migrationBuilder.CreateIndex(
                name: "IX_pontos_telemetria_tentativa_rota_id_sequencia",
                table: "pontos_telemetria",
                columns: new[] { "tentativa_rota_id", "sequencia" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tentativas_rota_piloto_id_criado_em",
                table: "tentativas_rota",
                columns: new[] { "piloto_id", "criado_em" });

            migrationBuilder.CreateIndex(
                name: "IX_tentativas_rota_rota_id_status_tempo_total",
                table: "tentativas_rota",
                columns: new[] { "rota_id", "status", "tempo_total" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pontos_telemetria");

            migrationBuilder.DropTable(
                name: "tentativas_rota");
        }
    }
}
