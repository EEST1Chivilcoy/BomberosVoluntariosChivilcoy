using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FireForce.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class SalidaDeLosVehiculosAfectados : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SalidaId",
                table: "Vehiculo",
                type: "int",
                nullable: true);

            // Hasta ahora un vehículo afectado llegaba a su salida solo por sus ocupantes, que son
            // damnificados de la salida. Los que tienen ocupantes quedan enlazados a esa salida; uno
            // sin ocupantes no tiene de dónde sacarla y queda sin salida.
            migrationBuilder.Sql(@"
                UPDATE Vehiculo v
                JOIN (
                    SELECT o.VehiculoAfectadoId, MIN(d.SalidaId) AS SalidaId
                    FROM OcupantesVehiculos o
                    JOIN Damnificados d ON d.DamnificadoSalidaId = o.DamnificadoSalidaId
                    GROUP BY o.VehiculoAfectadoId
                ) x ON x.VehiculoAfectadoId = v.VehiculoId
                SET v.SalidaId = x.SalidaId
                WHERE v.SalidaId IS NULL;");

            migrationBuilder.CreateIndex(
                name: "IX_Vehiculo_SalidaId",
                table: "Vehiculo",
                column: "SalidaId");

            migrationBuilder.AddForeignKey(
                name: "FK_Vehiculo_Salidas_SalidaId",
                table: "Vehiculo",
                column: "SalidaId",
                principalTable: "Salidas",
                principalColumn: "SalidaId",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Vehiculo_Salidas_SalidaId",
                table: "Vehiculo");

            migrationBuilder.DropIndex(
                name: "IX_Vehiculo_SalidaId",
                table: "Vehiculo");

            migrationBuilder.DropColumn(
                name: "SalidaId",
                table: "Vehiculo");
        }
    }
}
