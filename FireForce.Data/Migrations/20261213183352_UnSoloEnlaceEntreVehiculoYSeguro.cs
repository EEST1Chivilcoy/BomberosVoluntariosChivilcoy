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
            // Segunda de dos: la anterior (ElSeguroApuntaAlVehiculo) ya copió el enlace al seguro.
            // Acá solo se borra la columna vieja del lado del vehículo.
            migrationBuilder.DropForeignKey(
                name: "FK_Vehiculo_Seguro_SeguroId",
                table: "Vehiculo");

            migrationBuilder.DropIndex(
                name: "IX_Vehiculo_SeguroId",
                table: "Vehiculo");

            migrationBuilder.DropColumn(
                name: "SeguroId",
                table: "Vehiculo");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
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
