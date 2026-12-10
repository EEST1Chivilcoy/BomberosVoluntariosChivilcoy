using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FireForce.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class PersonaUnica : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Los datos de la persona (nombre, documento, contacto, foto) pasan de cada ficha al
            // usuario, y la tabla de fichas (Persona) pasa a llamarse Fichas con clave FichaId.
            // No se borra ni se recrea ninguna tabla: todo es renombrar, copiar y recién al final
            // quitar las columnas viejas. Ensayado sobre una copia de producción.

            // 0. Control previo. MySQL no deshace cambios de estructura: si esto va a fallar, tiene que
            //    fallar acá, antes de tocar nada. Si falla después del paso 1 no se puede reintentar: hay
            //    que restaurar la copia de seguridad.
            //    Cada control es una subconsulta que devuelve dos filas por cada caso encontrado, así
            //    que con un solo caso MySQL corta con "Subquery returns more than 1 row". El comentario
            //    de la sentencia que falló (queda en el log) dice qué hay que corregir en los datos.
            migrationBuilder.Sql(@"
                /* CONTROL: hay dos fichas del mismo tipo con el mismo documento. Un usuario no puede tener dos fichas iguales. */
                SELECT (SELECT 1 FROM (SELECT 1 AS n FROM Persona GROUP BY Tipo, Documento HAVING COUNT(*) > 1) a
                        UNION ALL
                        SELECT 1 FROM (SELECT 1 AS n FROM Persona GROUP BY Tipo, Documento HAVING COUNT(*) > 1) b);
            ");
            migrationBuilder.Sql(@"
                /* CONTROL: hay fichas de distinto tipo con el mismo documento y distinto nombre. Serían dos personas distintas unidas en un solo usuario. */
                SELECT (SELECT 1 FROM (SELECT 1 AS n FROM Persona GROUP BY Documento
                                       HAVING COUNT(DISTINCT UPPER(TRIM(Apellido)), UPPER(TRIM(Nombre))) > 1) a
                        UNION ALL
                        SELECT 1 FROM (SELECT 1 AS n FROM Persona GROUP BY Documento
                                       HAVING COUNT(DISTINCT UPPER(TRIM(Apellido)), UPPER(TRIM(Nombre))) > 1) b);
            ");
            migrationBuilder.Sql(@"
                /* CONTROL: hay fichas con un documento que no tiene 7 u 8 dígitos. El documento pasa a ser el nombre de usuario. */
                SELECT (SELECT 1 FROM Persona WHERE Documento NOT BETWEEN 1000000 AND 99999999
                        UNION ALL
                        SELECT 1 FROM Persona WHERE Documento NOT BETWEEN 1000000 AND 99999999);
            ");
            migrationBuilder.Sql(@"
                /* CONTROL: el documento provisorio de un usuario sin documento (1000000 + Id) coincide con el documento real de una ficha. */
                SELECT (SELECT 1 FROM Persona p JOIN AspNetUsers u ON p.Documento = 1000000 + u.Id
                        WHERE u.UserName NOT REGEXP '^[0-9]{7,8}$'
                        UNION ALL
                        SELECT 1 FROM Persona p JOIN AspNetUsers u ON p.Documento = 1000000 + u.Id
                        WHERE u.UserName NOT REGEXP '^[0-9]{7,8}$');
            ");
            // 1. Se sueltan las claves foráneas que apuntan a la tabla de fichas (se rearman al final).
            migrationBuilder.DropForeignKey(
                name: "FK_AscensoBomberos_Persona_PersonaId",
                table: "AscensoBomberos");

            migrationBuilder.DropForeignKey(
                name: "FK_BomberosSalida_Persona_PersonaId",
                table: "BomberosSalida");

            migrationBuilder.DropForeignKey(
                name: "FK_Brigadas_Persona_EncargadoPersonaId",
                table: "Brigadas");

            migrationBuilder.DropForeignKey(
                name: "FK_Contactos_Persona_PersonalId",
                table: "Contactos");

            migrationBuilder.DropForeignKey(
                name: "FK_Damnificados_fuerzaInterviniente_Salidas_FuerzaInterviniente~",
                table: "Damnificados");

            migrationBuilder.DropForeignKey(
                name: "FK_Dependencias_Persona_EncargadoPersonaId",
                table: "Dependencias");

            migrationBuilder.DropForeignKey(
                name: "FK_Imagen_Persona_PersonalId",
                table: "Imagen");

            migrationBuilder.DropForeignKey(
                name: "FK_Incidentes_Persona_EncargadoId",
                table: "Incidentes");

            migrationBuilder.DropForeignKey(
                name: "FK_Incidentes_Persona_SolicitanteId",
                table: "Incidentes");

            migrationBuilder.DropForeignKey(
                name: "FK_Licencias_Persona_PersonalId",
                table: "Licencias");

            migrationBuilder.DropForeignKey(
                name: "FK_MovilesSalida_Persona_PersonaId",
                table: "MovilesSalida");

            migrationBuilder.DropForeignKey(
                name: "FK_Movimientos_Persona_DestinoBomberoPersonaId",
                table: "Movimientos");

            migrationBuilder.DropForeignKey(
                name: "FK_MovimientosEquiposAutonomos_Persona_EncargadoId",
                table: "MovimientosEquiposAutonomos");

            migrationBuilder.DropForeignKey(
                name: "FK_MovimientosIncidente_Persona_AutorId",
                table: "MovimientosIncidente");

            migrationBuilder.DropForeignKey(
                name: "FK_PagoSocio_Persona_CobradorId",
                table: "PagoSocio");

            migrationBuilder.DropForeignKey(
                name: "FK_PagoSocio_Persona_ConfirmadoPorPersonaId",
                table: "PagoSocio");

            migrationBuilder.DropForeignKey(
                name: "FK_Salidas_Persona_EncargadoId",
                table: "Salidas");

            migrationBuilder.DropForeignKey(
                name: "FK_Salidas_Persona_QuienLlenoId",
                table: "Salidas");

            migrationBuilder.DropForeignKey(
                name: "FK_Sanciones_Persona_PersonaId",
                table: "Sanciones");

            migrationBuilder.DropForeignKey(
                name: "FK_Tareas_Persona_EncargadoId",
                table: "Tareas");

            migrationBuilder.DropForeignKey(
                name: "FK_Vehiculo_Persona_EncargadoId",
                table: "Vehiculo");

            migrationBuilder.DropForeignKey(
                name: "FK_Vehiculo_Persona_PersonalId",
                table: "Vehiculo");

            migrationBuilder.DropForeignKey(
                name: "FK_Persona_AspNetUsers_UsuarioId",
                table: "Persona");

            migrationBuilder.DropForeignKey(
                name: "FK_Persona_Comunicacion_EquipoId",
                table: "Persona");

            migrationBuilder.DropForeignKey(
                name: "FK_bombero_brigada_Brigadas_BrigadaId",
                table: "bombero_brigada");

            migrationBuilder.DropForeignKey(
                name: "FK_bombero_brigada_Persona_PersonaId",
                table: "bombero_brigada");

            migrationBuilder.DropForeignKey(
                name: "FK_bombero_dependencia_Dependencias_DependenciaId",
                table: "bombero_dependencia");

            migrationBuilder.DropForeignKey(
                name: "FK_bombero_dependencia_Persona_PersonaId",
                table: "bombero_dependencia");

            migrationBuilder.DropForeignKey(
                name: "FK_fuerzaInterviniente_Salidas_Fuerzas_FuerzaIntervinienteId",
                table: "fuerzaInterviniente_Salidas");

            migrationBuilder.DropForeignKey(
                name: "FK_fuerzaInterviniente_Salidas_Salidas_SalidaId",
                table: "fuerzaInterviniente_Salidas");

            // 2. Renombres que conservan el dato tal cual.
            migrationBuilder.RenameColumn(
                name: "VehiculoAfectado_Observaciones",
                table: "Vehiculo",
                newName: "VehiculoAfectadoObservaciones");

            migrationBuilder.RenameColumn(
                name: "PersonaId",
                table: "Sanciones",
                newName: "BomberoId");

            migrationBuilder.RenameIndex(
                name: "IX_Sanciones_PersonaId",
                table: "Sanciones",
                newName: "IX_Sanciones_BomberoId");

            migrationBuilder.RenameColumn(
                name: "ServicioEspecialFalsaAlarma_Detalles",
                table: "Salidas",
                newName: "ServicioEspecialFalsaAlarmaDetalles");

            migrationBuilder.RenameColumn(
                name: "ServicioEspecialColocaciónDriza_TipoLugar",
                table: "Salidas",
                newName: "ServicioEspecialColocaciónDrizaTipoLugar");

            migrationBuilder.RenameColumn(
                name: "ServicioEspecialColocaciónDriza_NombreEstablecimiento",
                table: "Salidas",
                newName: "ServicioEspecialColocaciónDrizaNombreEstablecimiento");

            migrationBuilder.RenameColumn(
                name: "IncendioVivienda_TipoLugar",
                table: "Salidas",
                newName: "IncendioViviendaTipoLugar");

            migrationBuilder.RenameColumn(
                name: "IncendioIndustria_TipoLugar",
                table: "Salidas",
                newName: "IncendioIndustriaTipoLugar");

            migrationBuilder.RenameColumn(
                name: "IncendioHospitalesYClinicas_TipoLugar",
                table: "Salidas",
                newName: "IncendioHospitalesYClinicasTipoLugar");

            migrationBuilder.RenameColumn(
                name: "IncendioForestal_TipoLugar",
                table: "Salidas",
                newName: "IncendioForestalTipoLugar");

            migrationBuilder.RenameColumn(
                name: "IncendioEstablecimientoPublico_TipoLugar",
                table: "Salidas",
                newName: "IncendioEstablecimientoPublicoTipoLugar");

            migrationBuilder.RenameColumn(
                name: "IncendioEstablecimientoEducativo_TipoLugar",
                table: "Salidas",
                newName: "IncendioEstablecimientoEducativoTipoLugar");

            migrationBuilder.RenameColumn(
                name: "FactorClimatico_Tipo",
                table: "Salidas",
                newName: "FactorClimaticoTipo");

            migrationBuilder.RenameColumn(
                name: "FactorClimatico_Evacuacion",
                table: "Salidas",
                newName: "FactorClimaticoEvacuacion");

            migrationBuilder.RenameColumn(
                name: "Accidente_Tipo",
                table: "Salidas",
                newName: "AccidenteTipo");

            migrationBuilder.RenameColumn(
                name: "ConfirmadoPorPersonaId",
                table: "PagoSocio",
                newName: "ConfirmadoPorFichaId");

            migrationBuilder.RenameIndex(
                name: "IX_PagoSocio_ConfirmadoPorPersonaId",
                table: "PagoSocio",
                newName: "IX_PagoSocio_ConfirmadoPorFichaId");

            migrationBuilder.RenameColumn(
                name: "Movimiento_EquipoAutonomoId",
                table: "MovimientosEquiposAutonomos",
                newName: "MovimientoEquipoAutonomoId");

            migrationBuilder.RenameColumn(
                name: "DestinoBomberoPersonaId",
                table: "Movimientos",
                newName: "DestinoBomberoFichaId");

            migrationBuilder.RenameIndex(
                name: "IX_Movimientos_DestinoBomberoPersonaId",
                table: "Movimientos",
                newName: "IX_Movimientos_DestinoBomberoFichaId");

            migrationBuilder.RenameColumn(
                name: "PersonaId",
                table: "MovilesSalida",
                newName: "ChoferId");

            migrationBuilder.RenameColumn(
                name: "Movil_SalidaId",
                table: "MovilesSalida",
                newName: "MovilSalidaId");

            migrationBuilder.RenameIndex(
                name: "IX_MovilesSalida_PersonaId",
                table: "MovilesSalida",
                newName: "IX_MovilesSalida_ChoferId");

            migrationBuilder.RenameColumn(
                name: "PersonalId",
                table: "Licencias",
                newName: "BomberoId");

            migrationBuilder.RenameIndex(
                name: "IX_Licencias_PersonalId",
                table: "Licencias",
                newName: "IX_Licencias_BomberoId");

            migrationBuilder.RenameColumn(
                name: "EncargadoPersonaId",
                table: "Dependencias",
                newName: "EncargadoId");

            migrationBuilder.RenameIndex(
                name: "IX_Dependencias_EncargadoPersonaId",
                table: "Dependencias",
                newName: "IX_Dependencias_EncargadoId");

            migrationBuilder.RenameColumn(
                name: "Damnificado_SalidaId",
                table: "Damnificados",
                newName: "DamnificadoSalidaId");

            migrationBuilder.RenameColumn(
                name: "EncargadoPersonaId",
                table: "Brigadas",
                newName: "EncargadoFichaId");

            migrationBuilder.RenameIndex(
                name: "IX_Brigadas_EncargadoPersonaId",
                table: "Brigadas",
                newName: "IX_Brigadas_EncargadoFichaId");

            migrationBuilder.RenameColumn(
                name: "PersonaId",
                table: "BomberosSalida",
                newName: "BomberoId");

            migrationBuilder.RenameIndex(
                name: "IX_BomberosSalida_PersonaId",
                table: "BomberosSalida",
                newName: "IX_BomberosSalida_BomberoId");

            migrationBuilder.RenameColumn(
                name: "NombreParaMostrar",
                table: "AspNetUsers",
                newName: "Nombre");

            migrationBuilder.RenameColumn(
                name: "PersonaId",
                table: "AscensoBomberos",
                newName: "BomberoId");

            migrationBuilder.RenameIndex(
                name: "IX_AscensoBomberos_PersonaId",
                table: "AscensoBomberos",
                newName: "IX_AscensoBomberos_BomberoId");

            migrationBuilder.RenameColumn(
                name: "PersonaId",
                table: "bombero_brigada",
                newName: "BomberoId");

            migrationBuilder.RenameTable(
                name: "bombero_brigada",
                newName: "BomberosPorBrigada");

            migrationBuilder.RenameIndex(
                name: "IX_bombero_brigada_BrigadaId",
                table: "BomberosPorBrigada",
                newName: "IX_BomberosPorBrigada_BrigadaId");

            migrationBuilder.RenameColumn(
                name: "PersonaId",
                table: "bombero_dependencia",
                newName: "BomberoId");

            migrationBuilder.RenameTable(
                name: "bombero_dependencia",
                newName: "BomberosPorDependencia");

            migrationBuilder.RenameIndex(
                name: "IX_bombero_dependencia_DependenciaId",
                table: "BomberosPorDependencia",
                newName: "IX_BomberosPorDependencia_DependenciaId");

            migrationBuilder.RenameTable(
                name: "fuerzaInterviniente_Salidas",
                newName: "FuerzasIntervinientesPorSalida");

            migrationBuilder.RenameIndex(
                name: "IX_fuerzaInterviniente_Salidas_FuerzaIntervinienteId",
                table: "FuerzasIntervinientesPorSalida",
                newName: "IX_FuerzasIntervinientesPorSalida_FuerzaIntervinienteId");

            migrationBuilder.RenameIndex(
                name: "IX_fuerzaInterviniente_Salidas_SalidaId",
                table: "FuerzasIntervinientesPorSalida",
                newName: "IX_FuerzasIntervinientesPorSalida_SalidaId");

            // 3. Columnas nuevas del usuario y de lo que pasa a ser suyo.
            migrationBuilder.AddColumn<string>(
                name: "Apellido",
                table: "AspNetUsers",
                type: "varchar(255)",
                maxLength: 255,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "CorreoInstitucional",
                table: "AspNetUsers",
                type: "varchar(100)",
                maxLength: 100,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "Direccion",
                table: "AspNetUsers",
                type: "varchar(255)",
                maxLength: 255,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<int>(
                name: "Documento",
                table: "AspNetUsers",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaNacimiento",
                table: "AspNetUsers",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GrupoSanguineo",
                table: "AspNetUsers",
                type: "varchar(255)",
                maxLength: 255,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "LugarNacimiento",
                table: "AspNetUsers",
                type: "varchar(255)",
                maxLength: 255,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "Sexo",
                table: "AspNetUsers",
                type: "varchar(255)",
                maxLength: 255,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<int>(
                name: "UsuarioId",
                table: "Contactos",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "UsuarioId",
                table: "Imagen",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "UsuarioId",
                table: "Vehiculo",
                type: "int",
                nullable: true);

            // 4. Un usuario por cada documento que todavía no tiene. Los usuarios que ya existían
            //    toman primero su documento del nombre de usuario. Todas las comparaciones son entre
            //    números: comparar textos de distinto origen falla en MySQL 8 cuando la conexión y la
            //    base no usan la misma colación ("Illegal mix of collations").
            migrationBuilder.Sql(@"
                UPDATE AspNetUsers SET Documento = CAST(UserName AS UNSIGNED) WHERE UserName REGEXP '^[0-9]{7,8}$';
            ");
            migrationBuilder.Sql(@"
                INSERT INTO AspNetUsers (UserName, NormalizedUserName, EmailConfirmed, SecurityStamp, ConcurrencyStamp,
                                         PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount,
                                         Nombre, Apellido, Documento, DebeCambiarContrasena)
                SELECT CAST(d.Documento AS CHAR), CAST(d.Documento AS CHAR), 0, UPPER(REPLACE(UUID(), '-', '')), UUID(),
                       0, 0, 1, 0, '', '', d.Documento, 0
                FROM (SELECT DISTINCT Documento FROM Persona WHERE UsuarioId IS NULL) d
                WHERE NOT EXISTS (SELECT 1 FROM AspNetUsers u WHERE u.Documento = d.Documento);
            ");
            // 5. Cada ficha queda en el usuario de su documento.
            migrationBuilder.Sql(@"
                UPDATE Persona p
                JOIN AspNetUsers u ON u.Documento = p.Documento
                SET p.UsuarioId = u.Id
                WHERE p.UsuarioId IS NULL;
            ");
            // 6. Datos personales: se toman de la ficha principal de cada usuario (la de bombero si
            //    tiene; si no, la de comisión; si no, la de cobrador). El control previo garantiza que
            //    todas las fichas de un documento llevan el mismo nombre. Los usuarios sin ficha
            //    conservan el nombre que tenían.
            migrationBuilder.Sql(@"
                UPDATE AspNetUsers u
                JOIN Persona p ON p.UsuarioId = u.Id
                 AND p.PersonaId = (SELECT MIN(p2.PersonaId) FROM Persona p2
                                    WHERE p2.UsuarioId = u.Id
                                      AND p2.Tipo = (SELECT MIN(p3.Tipo) FROM Persona p3 WHERE p3.UsuarioId = u.Id))
                SET u.Nombre = p.Nombre,
                    u.Apellido = p.Apellido,
                    u.Sexo = p.Sexo,
                    u.FechaNacimiento = p.FechaNacimiento,
                    u.LugarNacimiento = p.LugarNacimiento,
                    u.Direccion = p.Direccion,
                    u.GrupoSanguineo = p.GrupoSanguineo,
                    u.CorreoInstitucional = NULLIF(LOWER(TRIM(p.UPN)), '');
            ");
            // 7. Los usuarios que no ingresaban con un documento (cuentas de prueba creadas con un
            //    correo; en producción no hay) reciben uno provisorio.
            migrationBuilder.Sql(@"
                UPDATE AspNetUsers
                SET Documento = 1000000 + Id,
                    UserName = CAST(1000000 + Id AS CHAR),
                    NormalizedUserName = CAST(1000000 + Id AS CHAR)
                WHERE Documento = 0;
            ");

            // 8. Un correo institucional no puede quedar en dos usuarios: se conserva en el primero.
            migrationBuilder.Sql(@"
                UPDATE AspNetUsers u
                JOIN (SELECT CorreoInstitucional AS correo, MIN(Id) AS primero
                      FROM AspNetUsers WHERE CorreoInstitucional IS NOT NULL
                      GROUP BY CorreoInstitucional HAVING COUNT(*) > 1) d
                  ON d.correo = u.CorreoInstitucional AND u.Id <> d.primero
                SET u.CorreoInstitucional = NULL;
            ");
            // 9. Enlace con Microsoft: sale del identificador de Entra ID que cada ficha ya tenía guardado,
            //    que es inmutable. No se usa el correo.
            migrationBuilder.Sql(@"
                INSERT INTO AspNetUserLogins (LoginProvider, ProviderKey, ProviderDisplayName, UserId)
                SELECT 'Microsoft', k.Clave, 'Microsoft', MIN(k.UsuarioId)
                FROM (SELECT LOWER(CONVERT(EntraId USING utf8mb4)) AS Clave, UsuarioId FROM Persona WHERE EntraId IS NOT NULL) k
                WHERE NOT EXISTS (SELECT 1 FROM AspNetUserLogins l
                                  WHERE l.LoginProvider = 'Microsoft' AND l.ProviderKey = k.Clave COLLATE utf8mb4_bin)
                GROUP BY k.Clave;
            ");
            // 10. Contacto, foto y vehículos particulares pasan de la ficha al usuario. Si una persona
            //     tenía contacto o foto en dos fichas, queda el primero.
            migrationBuilder.Sql(@"
                UPDATE Contactos c JOIN Persona p ON p.PersonaId = c.PersonalId SET c.UsuarioId = p.UsuarioId;
            ");
            migrationBuilder.Sql(@"
                DELETE c FROM Contactos c
                JOIN (SELECT UsuarioId, MIN(ContactoId) AS primero FROM Contactos GROUP BY UsuarioId) d
                  ON d.UsuarioId = c.UsuarioId AND c.ContactoId <> d.primero;
            ");

            migrationBuilder.Sql(@"
                UPDATE Imagen i JOIN Persona p ON p.PersonaId = i.PersonalId SET i.UsuarioId = p.UsuarioId;
            ");

            migrationBuilder.Sql(@"
                DELETE i FROM Imagen i
                JOIN (SELECT UsuarioId, MIN(ImagenId) AS primero FROM Imagen WHERE UsuarioId IS NOT NULL GROUP BY UsuarioId) d
                  ON d.UsuarioId = i.UsuarioId AND i.ImagenId <> d.primero;
            ");

            migrationBuilder.Sql(@"
                UPDATE Vehiculo v JOIN Persona p ON p.PersonaId = v.PersonalId SET v.UsuarioId = p.UsuarioId;
            ");

            // 11. Recién ahora se quita lo viejo: los datos ya están en el usuario.
            migrationBuilder.DropIndex(
                name: "IX_Contactos_PersonalId",
                table: "Contactos");

            migrationBuilder.DropColumn(
                name: "PersonalId",
                table: "Contactos");

            migrationBuilder.DropIndex(
                name: "IX_Imagen_PersonalId",
                table: "Imagen");

            migrationBuilder.DropColumn(
                name: "PersonalId",
                table: "Imagen");

            migrationBuilder.DropIndex(
                name: "IX_Vehiculo_PersonalId",
                table: "Vehiculo");

            migrationBuilder.DropColumn(
                name: "PersonalId",
                table: "Vehiculo");

            migrationBuilder.AlterColumn<int>(
                name: "UsuarioId",
                table: "Contactos",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.DropIndex(
                name: "IX_Persona_EntraId",
                table: "Persona");

            migrationBuilder.DropIndex(
                name: "IX_Persona_UsuarioId",
                table: "Persona");

            migrationBuilder.DropColumn(
                name: "Nombre",
                table: "Persona");

            migrationBuilder.DropColumn(
                name: "Apellido",
                table: "Persona");

            migrationBuilder.DropColumn(
                name: "Documento",
                table: "Persona");

            migrationBuilder.DropColumn(
                name: "Sexo",
                table: "Persona");

            migrationBuilder.DropColumn(
                name: "Residencia",
                table: "Persona");

            migrationBuilder.DropColumn(
                name: "Direccion",
                table: "Persona");

            migrationBuilder.DropColumn(
                name: "Edad",
                table: "Persona");

            migrationBuilder.DropColumn(
                name: "GrupoSanguineo",
                table: "Persona");

            migrationBuilder.DropColumn(
                name: "FechaNacimiento",
                table: "Persona");

            migrationBuilder.DropColumn(
                name: "LugarNacimiento",
                table: "Persona");

            migrationBuilder.DropColumn(
                name: "EntraId",
                table: "Persona");

            migrationBuilder.DropColumn(
                name: "UPN",
                table: "Persona");

            // 12. La tabla de fichas: mismo contenido y mismas claves, con sus nombres nuevos.
            migrationBuilder.AlterColumn<int>(
                name: "UsuarioId",
                table: "Persona",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.RenameColumn(
                name: "Estado",
                table: "Persona",
                newName: "BomberoEstado");

            migrationBuilder.RenameColumn(
                name: "Grado",
                table: "Persona",
                newName: "BomberoGrado");

            migrationBuilder.RenameColumn(
                name: "ComisionDirectiva_Estado",
                table: "Persona",
                newName: "ComisionEstado");

            migrationBuilder.RenameColumn(
                name: "ComisionDirectiva_Grado",
                table: "Persona",
                newName: "ComisionGrado");

            migrationBuilder.RenameColumn(
                name: "Cobrador_Estado",
                table: "Persona",
                newName: "CobradorEstado");

            migrationBuilder.RenameColumn(
                name: "PersonaId",
                table: "Persona",
                newName: "FichaId");

            migrationBuilder.RenameTable(
                name: "Persona",
                newName: "Fichas");

            migrationBuilder.RenameIndex(
                name: "IX_Persona_EquipoId",
                table: "Fichas",
                newName: "IX_Fichas_EquipoId");

            migrationBuilder.RenameIndex(
                name: "IX_Persona_NumeroLegajo",
                table: "Fichas",
                newName: "IX_Fichas_NumeroLegajo");

            // 13. Índices nuevos.
            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_CorreoInstitucional",
                table: "AspNetUsers",
                column: "CorreoInstitucional",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_Documento",
                table: "AspNetUsers",
                column: "Documento",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Fichas_UsuarioId_Tipo",
                table: "Fichas",
                columns: new[] { "UsuarioId", "Tipo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Contactos_UsuarioId",
                table: "Contactos",
                column: "UsuarioId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Imagen_UsuarioId",
                table: "Imagen",
                column: "UsuarioId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Vehiculo_UsuarioId",
                table: "Vehiculo",
                column: "UsuarioId");

            // 14. Se rearman las claves foráneas, ahora hacia Fichas y hacia el usuario.
            migrationBuilder.AddForeignKey(
                name: "FK_AscensoBomberos_Fichas_BomberoId",
                table: "AscensoBomberos",
                column: "BomberoId",
                principalTable: "Fichas",
                principalColumn: "FichaId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_BomberosSalida_Fichas_BomberoId",
                table: "BomberosSalida",
                column: "BomberoId",
                principalTable: "Fichas",
                principalColumn: "FichaId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Brigadas_Fichas_EncargadoFichaId",
                table: "Brigadas",
                column: "EncargadoFichaId",
                principalTable: "Fichas",
                principalColumn: "FichaId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Contactos_AspNetUsers_UsuarioId",
                table: "Contactos",
                column: "UsuarioId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Damnificados_FuerzasIntervinientesPorSalida_FuerzaIntervinie~",
                table: "Damnificados",
                column: "FuerzaIntervinienteId",
                principalTable: "FuerzasIntervinientesPorSalida",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Dependencias_Fichas_EncargadoId",
                table: "Dependencias",
                column: "EncargadoId",
                principalTable: "Fichas",
                principalColumn: "FichaId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Imagen_AspNetUsers_UsuarioId",
                table: "Imagen",
                column: "UsuarioId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Incidentes_Fichas_EncargadoId",
                table: "Incidentes",
                column: "EncargadoId",
                principalTable: "Fichas",
                principalColumn: "FichaId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Incidentes_Fichas_SolicitanteId",
                table: "Incidentes",
                column: "SolicitanteId",
                principalTable: "Fichas",
                principalColumn: "FichaId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Licencias_Fichas_BomberoId",
                table: "Licencias",
                column: "BomberoId",
                principalTable: "Fichas",
                principalColumn: "FichaId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_MovilesSalida_Fichas_ChoferId",
                table: "MovilesSalida",
                column: "ChoferId",
                principalTable: "Fichas",
                principalColumn: "FichaId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Movimientos_Fichas_DestinoBomberoFichaId",
                table: "Movimientos",
                column: "DestinoBomberoFichaId",
                principalTable: "Fichas",
                principalColumn: "FichaId");

            migrationBuilder.AddForeignKey(
                name: "FK_MovimientosEquiposAutonomos_Fichas_EncargadoId",
                table: "MovimientosEquiposAutonomos",
                column: "EncargadoId",
                principalTable: "Fichas",
                principalColumn: "FichaId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_MovimientosIncidente_Fichas_AutorId",
                table: "MovimientosIncidente",
                column: "AutorId",
                principalTable: "Fichas",
                principalColumn: "FichaId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PagoSocio_Fichas_CobradorId",
                table: "PagoSocio",
                column: "CobradorId",
                principalTable: "Fichas",
                principalColumn: "FichaId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_PagoSocio_Fichas_ConfirmadoPorFichaId",
                table: "PagoSocio",
                column: "ConfirmadoPorFichaId",
                principalTable: "Fichas",
                principalColumn: "FichaId");

            migrationBuilder.AddForeignKey(
                name: "FK_Salidas_Fichas_EncargadoId",
                table: "Salidas",
                column: "EncargadoId",
                principalTable: "Fichas",
                principalColumn: "FichaId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Salidas_Fichas_QuienLlenoId",
                table: "Salidas",
                column: "QuienLlenoId",
                principalTable: "Fichas",
                principalColumn: "FichaId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Sanciones_Fichas_BomberoId",
                table: "Sanciones",
                column: "BomberoId",
                principalTable: "Fichas",
                principalColumn: "FichaId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Tareas_Fichas_EncargadoId",
                table: "Tareas",
                column: "EncargadoId",
                principalTable: "Fichas",
                principalColumn: "FichaId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Vehiculo_AspNetUsers_UsuarioId",
                table: "Vehiculo",
                column: "UsuarioId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Vehiculo_Fichas_EncargadoId",
                table: "Vehiculo",
                column: "EncargadoId",
                principalTable: "Fichas",
                principalColumn: "FichaId",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Fichas_AspNetUsers_UsuarioId",
                table: "Fichas",
                column: "UsuarioId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Fichas_Comunicacion_EquipoId",
                table: "Fichas",
                column: "EquipoId",
                principalTable: "Comunicacion",
                principalColumn: "ComunicacionId",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_BomberosPorBrigada_Brigadas_BrigadaId",
                table: "BomberosPorBrigada",
                column: "BrigadaId",
                principalTable: "Brigadas",
                principalColumn: "BrigadaId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_BomberosPorBrigada_Fichas_BomberoId",
                table: "BomberosPorBrigada",
                column: "BomberoId",
                principalTable: "Fichas",
                principalColumn: "FichaId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_BomberosPorDependencia_Dependencias_DependenciaId",
                table: "BomberosPorDependencia",
                column: "DependenciaId",
                principalTable: "Dependencias",
                principalColumn: "DependenciaId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_BomberosPorDependencia_Fichas_BomberoId",
                table: "BomberosPorDependencia",
                column: "BomberoId",
                principalTable: "Fichas",
                principalColumn: "FichaId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_FuerzasIntervinientesPorSalida_Fuerzas_FuerzaIntervinienteId",
                table: "FuerzasIntervinientesPorSalida",
                column: "FuerzaIntervinienteId",
                principalTable: "Fuerzas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FuerzasIntervinientesPorSalida_Salidas_SalidaId",
                table: "FuerzasIntervinientesPorSalida",
                column: "SalidaId",
                principalTable: "Salidas",
                principalColumn: "SalidaId",
                onDelete: ReferentialAction.Cascade);

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // No hay vuelta atrás automática: los datos de la persona se unificaron en el usuario y
            // las columnas originales de las fichas ya no existen. Para deshacer esta migración
            // hay que restaurar la copia de seguridad tomada antes de aplicarla.
            throw new NotSupportedException(
                "La migración PersonaUnica no se puede revertir. Restaurá la copia de seguridad previa.");
        }
    }
}
