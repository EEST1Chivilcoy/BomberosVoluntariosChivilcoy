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
            // Control previo, antes de tocar nada: si hay datos que el índice rechazaría, la migración
            // corta acá con "Subquery returns more than 1 row", y el comentario de la sentencia que
            // falló (queda en el log) dice qué hay que corregir.
            migrationBuilder.Sql(@"
                /* CONTROL: hay dos salidas con el mismo número de parte en el mismo año. */
                SELECT (SELECT 1 FROM (SELECT 1 AS n FROM Salidas GROUP BY AnioNumeroParte, NumeroParte HAVING COUNT(*) > 1) a
                        UNION ALL
                        SELECT 1 FROM (SELECT 1 AS n FROM Salidas GROUP BY AnioNumeroParte, NumeroParte HAVING COUNT(*) > 1) b);
            ");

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
