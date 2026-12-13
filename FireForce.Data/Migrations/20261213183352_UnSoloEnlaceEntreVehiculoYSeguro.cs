using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FireForce.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class UnSoloEnlaceEntreVehiculoYSeguro : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // El enlace que estaba del lado del vehículo pasa al seguro antes de borrar la columna.
            migrationBuilder.Sql(@"
                UPDATE Seguro s
                JOIN Vehiculo v ON v.SeguroId = s.SeguroId
                SET s.VehiculoId = v.VehiculoId
                WHERE s.VehiculoId IS NULL;");

            migrationBuilder.DropForeignKey(
                name: "FK_Vehiculo_Seguro_SeguroId",
                table: "Vehiculo");

            migrationBuilder.DropIndex(
                name: "IX_Vehiculo_SeguroId",
                table: "Vehiculo");

            migrationBuilder.DropColumn(
                name: "SeguroId",
                table: "Vehiculo");

            // MySQL no deja borrar el índice que usa una clave foránea: se quita la clave, se cambia
            // el índice por uno único (un seguro por vehículo) y se vuelve a poner la misma clave.
            migrationBuilder.DropForeignKey(
                name: "FK_Seguro_Vehiculo_VehiculoId",
                table: "Seguro");

            migrationBuilder.DropIndex(
                name: "IX_Seguro_VehiculoId",
                table: "Seguro");

            migrationBuilder.CreateIndex(
                name: "IX_Seguro_VehiculoId",
                table: "Seguro",
                column: "VehiculoId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Seguro_Vehiculo_VehiculoId",
                table: "Seguro",
                column: "VehiculoId",
                principalTable: "Vehiculo",
                principalColumn: "VehiculoId",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Seguro_Vehiculo_VehiculoId",
                table: "Seguro");

            migrationBuilder.DropIndex(
                name: "IX_Seguro_VehiculoId",
                table: "Seguro");

            migrationBuilder.CreateIndex(
                name: "IX_Seguro_VehiculoId",
                table: "Seguro",
                column: "VehiculoId");

            migrationBuilder.AddForeignKey(
                name: "FK_Seguro_Vehiculo_VehiculoId",
                table: "Seguro",
                column: "VehiculoId",
                principalTable: "Vehiculo",
                principalColumn: "VehiculoId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddColumn<int>(
                name: "SeguroId",
                table: "Vehiculo",
                type: "int",
                nullable: true);

            migrationBuilder.Sql(@"
                UPDATE Vehiculo v
                JOIN Seguro s ON s.VehiculoId = v.VehiculoId
                SET v.SeguroId = s.SeguroId;");

            migrationBuilder.CreateIndex(
                name: "IX_Vehiculo_SeguroId",
                table: "Vehiculo",
                column: "SeguroId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Vehiculo_Seguro_SeguroId",
                table: "Vehiculo",
                column: "SeguroId",
                principalTable: "Seguro",
                principalColumn: "SeguroId",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
