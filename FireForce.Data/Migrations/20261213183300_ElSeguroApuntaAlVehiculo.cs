using FireForce.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FireForce.Core.Data.Migrations
{
    /// <summary>
    /// Primera de dos: el enlace entre un vehículo afectado y su seguro pasa a estar solo del lado del
    /// seguro (Seguro.VehiculoId, único). Copia el enlace que estaba del lado del vehículo y deja la
    /// columna vieja en su lugar; la borra la migración siguiente, UnSoloEnlaceEntreVehiculoYSeguro.
    /// </summary>
    [DbContext(typeof(BomberosDbContext))]
    [Migration("20261213183300_ElSeguroApuntaAlVehiculo")]
    public partial class ElSeguroApuntaAlVehiculo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Control previo, antes de tocar nada (MySQL no deshace cambios de estructura). Cada control
            // es una subconsulta que devuelve dos filas por cada caso encontrado, así que con un solo
            // caso MySQL corta con "Subquery returns more than 1 row". El comentario de la sentencia que
            // falló (queda en el log) dice qué hay que corregir en los datos.
            migrationBuilder.Sql(@"
                /* CONTROL: un vehículo apunta a un seguro que ya apunta a otro vehículo. */
                SELECT (SELECT 1 FROM Vehiculo v JOIN Seguro s ON s.SeguroId = v.SeguroId
                        WHERE s.VehiculoId IS NOT NULL AND s.VehiculoId <> v.VehiculoId
                        UNION ALL
                        SELECT 1 FROM Vehiculo v JOIN Seguro s ON s.SeguroId = v.SeguroId
                        WHERE s.VehiculoId IS NOT NULL AND s.VehiculoId <> v.VehiculoId);
            ");
            migrationBuilder.Sql(@"
                /* CONTROL: un vehículo quedaría con dos seguros. Un vehículo afectado tiene a lo sumo uno. */
                SELECT (SELECT 1 FROM (SELECT x.VehiculoId FROM (
                            SELECT VehiculoId FROM Seguro WHERE VehiculoId IS NOT NULL
                            UNION ALL
                            SELECT v.VehiculoId FROM Vehiculo v JOIN Seguro s ON s.SeguroId = v.SeguroId WHERE s.VehiculoId IS NULL
                        ) x GROUP BY x.VehiculoId HAVING COUNT(*) > 1) a
                        UNION ALL
                        SELECT 1 FROM (SELECT x.VehiculoId FROM (
                            SELECT VehiculoId FROM Seguro WHERE VehiculoId IS NOT NULL
                            UNION ALL
                            SELECT v.VehiculoId FROM Vehiculo v JOIN Seguro s ON s.SeguroId = v.SeguroId WHERE s.VehiculoId IS NULL
                        ) x GROUP BY x.VehiculoId HAVING COUNT(*) > 1) b);
            ");

            // El enlace que estaba del lado del vehículo pasa al seguro.
            migrationBuilder.Sql(@"
                UPDATE Seguro s
                JOIN Vehiculo v ON v.SeguroId = s.SeguroId
                SET s.VehiculoId = v.VehiculoId
                WHERE s.VehiculoId IS NULL;");

            // MySQL no deja borrar el índice que usa una clave foránea: se quita la clave, se cambia el
            // índice por uno único (un seguro por vehículo) y se vuelve a poner la misma clave.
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
        }
    }
}
