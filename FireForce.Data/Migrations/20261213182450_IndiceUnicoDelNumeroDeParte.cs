using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FireForce.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class IndiceUnicoDelNumeroDeParte : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Salidas_AnioNumeroParte_NumeroParte",
                table: "Salidas",
                columns: new[] { "AnioNumeroParte", "NumeroParte" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Salidas_AnioNumeroParte_NumeroParte",
                table: "Salidas");
        }
    }
}
