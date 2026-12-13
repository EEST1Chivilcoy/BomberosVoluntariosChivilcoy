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
