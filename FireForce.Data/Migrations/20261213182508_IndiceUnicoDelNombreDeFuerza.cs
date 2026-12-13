using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FireForce.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class IndiceUnicoDelNombreDeFuerza : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Control previo, antes de tocar nada: si hay datos que el índice rechazaría, la migración
            // corta acá con "Subquery returns more than 1 row", y el comentario de la sentencia que
            // falló (queda en el log) dice qué hay que corregir.
            migrationBuilder.Sql(@"
                /* CONTROL: hay dos fuerzas con el mismo nombre (sin distinguir mayúsculas ni espacios en los extremos). */
                SELECT (SELECT 1 FROM (SELECT 1 AS n FROM Fuerzas WHERE NombreFuerza IS NOT NULL GROUP BY LOWER(TRIM(NombreFuerza)) HAVING COUNT(*) > 1) a
                        UNION ALL
                        SELECT 1 FROM (SELECT 1 AS n FROM Fuerzas WHERE NombreFuerza IS NOT NULL GROUP BY LOWER(TRIM(NombreFuerza)) HAVING COUNT(*) > 1) b);
            ");
            migrationBuilder.Sql(@"
                /* CONTROL: hay una fuerza con un nombre de más de 255 caracteres, que no entra en la columna nueva. */
                SELECT (SELECT 1 FROM (SELECT 1 AS n FROM Fuerzas WHERE CHAR_LENGTH(NombreFuerza) > 255) a
                        UNION ALL
                        SELECT 1 FROM (SELECT 1 AS n FROM Fuerzas WHERE CHAR_LENGTH(NombreFuerza) > 255) b);
            ");

            migrationBuilder.AlterColumn<string>(
                name: "NombreFuerza",
                table: "Fuerzas",
                type: "varchar(255)",
                maxLength: 255,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "longtext",
                oldNullable: true)
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_Fuerzas_NombreFuerza",
                table: "Fuerzas",
                column: "NombreFuerza",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Fuerzas_NombreFuerza",
                table: "Fuerzas");

            migrationBuilder.AlterColumn<string>(
                name: "NombreFuerza",
                table: "Fuerzas",
                type: "longtext",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "varchar(255)",
                oldMaxLength: 255,
                oldNullable: true)
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");
        }
    }
}
