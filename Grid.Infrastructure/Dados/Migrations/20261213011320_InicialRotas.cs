using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NetTopologySuite.Geometries;

#nullable disable

namespace Grid.Infrastructure.Dados.Migrations
{
    /// <inheritdoc />
    public partial class InicialRotas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:postgis", ",,");

            migrationBuilder.CreateTable(
                name: "rotas",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    criado_por_piloto_id = table.Column<Guid>(type: "uuid", nullable: true),
                    nome = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    descricao = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    distancia_metros = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    ponto_largada = table.Column<Point>(type: "geography (point, 4326)", nullable: false),
                    ponto_chegada = table.Column<Point>(type: "geography (point, 4326)", nullable: false),
                    nome_local_largada = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    nome_local_chegada = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    trajeto = table.Column<LineString>(type: "geography (linestring, 4326)", nullable: false),
                    raio_largada_metros = table.Column<double>(type: "double precision", nullable: false),
                    raio_chegada_metros = table.Column<double>(type: "double precision", nullable: false),
                    tolerancia_desvio_metros = table.Column<double>(type: "double precision", nullable: false),
                    oficial = table.Column<bool>(type: "boolean", nullable: false),
                    publica = table.Column<bool>(type: "boolean", nullable: false),
                    cidade = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    estado = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    criado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    atualizado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_rotas", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "usuarios",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    email = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    email_normalizado = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    senha_hash = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    ativo = table.Column<bool>(type: "boolean", nullable: false),
                    criado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    atualizado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_usuarios", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "pilotos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    apelido = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    nome_completo = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    url_avatar = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    regiao = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    pontuacao_elo = table.Column<int>(type: "integer", nullable: false),
                    aceitou_termo_seguranca = table.Column<bool>(type: "boolean", nullable: false),
                    versao_termo_seguranca = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    termo_seguranca_aceito_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    criado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    atualizado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pilotos", x => x.id);
                    table.ForeignKey(
                        name: "FK_pilotos_usuarios_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_pilotos_apelido",
                table: "pilotos",
                column: "apelido",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_pilotos_usuario_id",
                table: "pilotos",
                column: "usuario_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_rotas_ponto_chegada",
                table: "rotas",
                column: "ponto_chegada")
                .Annotation("Npgsql:IndexMethod", "gist");

            migrationBuilder.CreateIndex(
                name: "IX_rotas_ponto_largada",
                table: "rotas",
                column: "ponto_largada")
                .Annotation("Npgsql:IndexMethod", "gist");

            migrationBuilder.CreateIndex(
                name: "IX_rotas_publica_oficial_nome",
                table: "rotas",
                columns: new[] { "publica", "oficial", "nome" },
                descending: new[] { false, true, false });

            migrationBuilder.CreateIndex(
                name: "IX_rotas_trajeto",
                table: "rotas",
                column: "trajeto")
                .Annotation("Npgsql:IndexMethod", "gist");

            migrationBuilder.CreateIndex(
                name: "IX_usuarios_email_normalizado",
                table: "usuarios",
                column: "email_normalizado",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pilotos");

            migrationBuilder.DropTable(
                name: "rotas");

            migrationBuilder.DropTable(
                name: "usuarios");
        }
    }
}
