using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FireForce.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class NombresBienEscritos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Las columnas que cambian solo en mayúsculas o en una tilde se renombran en dos pasos,
            // con un nombre intermedio: para MySQL los nombres viejo y nuevo son el mismo.
            migrationBuilder.DropForeignKey(
                name: "FK_Movimientos_Materiales_MaterialesMaterialId",
                table: "Movimientos");

            migrationBuilder.RenameColumn(
                name: "FechaDeVencimineto",
                table: "Seguro",
                newName: "FechaDeVencimiento");

            migrationBuilder.RenameColumn(
                name: "SacionArea",
                table: "Sanciones",
                newName: "SancionArea");

            migrationBuilder.RenameColumn(
                name: "ServicioEspecialColocaciónDrizaTipoLugar",
                table: "Salidas",
                newName: "ServicioEspecialColocacionDrizaTipoLugarRenombrando");

            migrationBuilder.RenameColumn(
                name: "ServicioEspecialColocacionDrizaTipoLugarRenombrando",
                table: "Salidas",
                newName: "ServicioEspecialColocacionDrizaTipoLugar");

            migrationBuilder.RenameColumn(
                name: "ServicioEspecialColocaciónDrizaNombreEstablecimiento",
                table: "Salidas",
                newName: "ServicioEspecialColocacionDrizaNombreEstablecimientoRenombrando");

            migrationBuilder.RenameColumn(
                name: "ServicioEspecialColocacionDrizaNombreEstablecimientoRenombrando",
                table: "Salidas",
                newName: "ServicioEspecialColocacionDrizaNombreEstablecimiento");

            migrationBuilder.RenameColumn(
                name: "esComisionDirectiva",
                table: "Movimientos",
                newName: "EsComisionDirectivaRenombrando");

            migrationBuilder.RenameColumn(
                name: "EsComisionDirectivaRenombrando",
                table: "Movimientos",
                newName: "EsComisionDirectiva");

            migrationBuilder.RenameColumn(
                name: "MaterialesMaterialId",
                table: "Movimientos",
                newName: "MaterialId");

            migrationBuilder.RenameIndex(
                name: "IX_Movimientos_MaterialesMaterialId",
                table: "Movimientos",
                newName: "IX_Movimientos_MaterialId");

            migrationBuilder.RenameColumn(
                name: "TipoConbustible",
                table: "MovilesSalida",
                newName: "TipoCombustible");

            migrationBuilder.RenameColumn(
                name: "Discriminator",
                table: "HistorialSocios",
                newName: "Tipo");

            migrationBuilder.RenameColumn(
                name: "EncargadoApellidoyNombre",
                table: "FuerzasIntervinientesPorSalida",
                newName: "EncargadoApellidoYNombreRenombrando");

            migrationBuilder.RenameColumn(
                name: "EncargadoApellidoYNombreRenombrando",
                table: "FuerzasIntervinientesPorSalida",
                newName: "EncargadoApellidoYNombre");

            migrationBuilder.RenameColumn(
                name: "NumeroLibero",
                table: "AscensoBomberos",
                newName: "NumeroLibro");

            migrationBuilder.AddForeignKey(
                name: "FK_Movimientos_Materiales_MaterialId",
                table: "Movimientos",
                column: "MaterialId",
                principalTable: "Materiales",
                principalColumn: "MaterialId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Movimientos_Materiales_MaterialId",
                table: "Movimientos");

            migrationBuilder.RenameColumn(
                name: "FechaDeVencimiento",
                table: "Seguro",
                newName: "FechaDeVencimineto");

            migrationBuilder.RenameColumn(
                name: "SancionArea",
                table: "Sanciones",
                newName: "SacionArea");

            migrationBuilder.RenameColumn(
                name: "ServicioEspecialColocacionDrizaTipoLugar",
                table: "Salidas",
                newName: "ServicioEspecialColocaciónDrizaTipoLugarRenombrando");

            migrationBuilder.RenameColumn(
                name: "ServicioEspecialColocaciónDrizaTipoLugarRenombrando",
                table: "Salidas",
                newName: "ServicioEspecialColocaciónDrizaTipoLugar");

            migrationBuilder.RenameColumn(
                name: "ServicioEspecialColocacionDrizaNombreEstablecimiento",
                table: "Salidas",
                newName: "ServicioEspecialColocaciónDrizaNombreEstablecimientoRenombrando");

            migrationBuilder.RenameColumn(
                name: "ServicioEspecialColocaciónDrizaNombreEstablecimientoRenombrando",
                table: "Salidas",
                newName: "ServicioEspecialColocaciónDrizaNombreEstablecimiento");

            migrationBuilder.RenameColumn(
                name: "EsComisionDirectiva",
                table: "Movimientos",
                newName: "esComisionDirectivaRenombrando");

            migrationBuilder.RenameColumn(
                name: "esComisionDirectivaRenombrando",
                table: "Movimientos",
                newName: "esComisionDirectiva");

            migrationBuilder.RenameColumn(
                name: "MaterialId",
                table: "Movimientos",
                newName: "MaterialesMaterialId");

            migrationBuilder.RenameIndex(
                name: "IX_Movimientos_MaterialId",
                table: "Movimientos",
                newName: "IX_Movimientos_MaterialesMaterialId");

            migrationBuilder.RenameColumn(
                name: "TipoCombustible",
                table: "MovilesSalida",
                newName: "TipoConbustible");

            migrationBuilder.RenameColumn(
                name: "Tipo",
                table: "HistorialSocios",
                newName: "Discriminator");

            migrationBuilder.RenameColumn(
                name: "EncargadoApellidoYNombre",
                table: "FuerzasIntervinientesPorSalida",
                newName: "EncargadoApellidoyNombreRenombrando");

            migrationBuilder.RenameColumn(
                name: "EncargadoApellidoyNombreRenombrando",
                table: "FuerzasIntervinientesPorSalida",
                newName: "EncargadoApellidoyNombre");

            migrationBuilder.RenameColumn(
                name: "NumeroLibro",
                table: "AscensoBomberos",
                newName: "NumeroLibero");

            migrationBuilder.AddForeignKey(
                name: "FK_Movimientos_Materiales_MaterialesMaterialId",
                table: "Movimientos",
                column: "MaterialesMaterialId",
                principalTable: "Materiales",
                principalColumn: "MaterialId");
        }
    }
}
