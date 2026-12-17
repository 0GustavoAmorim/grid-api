using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Grid.Infrastructure.Dados.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarAuthTokensSeguranca : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_pilotos_apelido",
                table: "pilotos");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "bloqueado_ate",
                table: "usuarios",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "tentativas_falhas_login",
                table: "usuarios",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "apelido_normalizado",
                table: "pilotos",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "tokens_atualizacao",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    familia_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    expira_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    revogado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    substituido_por_token_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    dispositivo_info = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    criado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    atualizado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tokens_atualizacao", x => x.id);
                    table.ForeignKey(
                        name: "FK_tokens_atualizacao_usuarios_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_pilotos_apelido_normalizado",
                table: "pilotos",
                column: "apelido_normalizado",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tokens_atualizacao_familia_id",
                table: "tokens_atualizacao",
                column: "familia_id");

            migrationBuilder.CreateIndex(
                name: "IX_tokens_atualizacao_token_hash",
                table: "tokens_atualizacao",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tokens_atualizacao_usuario_id_expira_em",
                table: "tokens_atualizacao",
                columns: new[] { "usuario_id", "expira_em" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "tokens_atualizacao");

            migrationBuilder.DropIndex(
                name: "IX_pilotos_apelido_normalizado",
                table: "pilotos");

            migrationBuilder.DropColumn(
                name: "bloqueado_ate",
                table: "usuarios");

            migrationBuilder.DropColumn(
                name: "tentativas_falhas_login",
                table: "usuarios");

            migrationBuilder.DropColumn(
                name: "apelido_normalizado",
                table: "pilotos");

            migrationBuilder.CreateIndex(
                name: "IX_pilotos_apelido",
                table: "pilotos",
                column: "apelido",
                unique: true);
        }
    }
}
