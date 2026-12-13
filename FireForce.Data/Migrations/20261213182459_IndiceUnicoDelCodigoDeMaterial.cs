using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FireForce.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class IndiceUnicoDelCodigoDeMaterial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Control previo, antes de tocar nada: si hay datos que el índice rechazaría, la migración
            // corta acá con "Subquery returns more than 1 row", y el comentario de la sentencia que
            // falló (queda en el log) dice qué hay que corregir.
            migrationBuilder.Sql(@"
                /* CONTROL: hay dos materiales con el mismo código. */
                SELECT (SELECT 1 FROM (SELECT 1 AS n FROM Materiales WHERE Codigo IS NOT NULL GROUP BY LOWER(TRIM(Codigo)) HAVING COUNT(*) > 1) a
                        UNION ALL
                        SELECT 1 FROM (SELECT 1 AS n FROM Materiales WHERE Codigo IS NOT NULL GROUP BY LOWER(TRIM(Codigo)) HAVING COUNT(*) > 1) b);
            ");

            migrationBuilder.CreateIndex(
                name: "IX_Materiales_Codigo",
                table: "Materiales",
                column: "Codigo",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Materiales_Codigo",
                table: "Materiales");
        }
    }
}
