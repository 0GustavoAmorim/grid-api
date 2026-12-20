using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Grid.Infrastructure.Dados.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarFkCriadorRota : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_rotas_criado_por_piloto_id",
                table: "rotas",
                column: "criado_por_piloto_id");

            migrationBuilder.AddForeignKey(
                name: "FK_rotas_pilotos_criado_por_piloto_id",
                table: "rotas",
                column: "criado_por_piloto_id",
                principalTable: "pilotos",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_rotas_pilotos_criado_por_piloto_id",
                table: "rotas");

            migrationBuilder.DropIndex(
                name: "IX_rotas_criado_por_piloto_id",
                table: "rotas");
        }
    }
}
