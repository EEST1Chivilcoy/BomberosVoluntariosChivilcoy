using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FireForce.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class AutorDeLaResolucionDelPago : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ResueltoPorUsuarioId",
                table: "PagoSocio",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PagoSocio_ResueltoPorUsuarioId",
                table: "PagoSocio",
                column: "ResueltoPorUsuarioId");

            migrationBuilder.AddForeignKey(
                name: "FK_PagoSocio_AspNetUsers_ResueltoPorUsuarioId",
                table: "PagoSocio",
                column: "ResueltoPorUsuarioId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PagoSocio_AspNetUsers_ResueltoPorUsuarioId",
                table: "PagoSocio");

            migrationBuilder.DropIndex(
                name: "IX_PagoSocio_ResueltoPorUsuarioId",
                table: "PagoSocio");

            migrationBuilder.DropColumn(
                name: "ResueltoPorUsuarioId",
                table: "PagoSocio");
        }
    }
}
