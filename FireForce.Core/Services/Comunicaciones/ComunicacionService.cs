using FireForce.Client.Services;
using FireForce.Core.Services.Comun;
using FireForce.Data;
using FireForce.Data.Models.Grupos.Dependencias.Comunicaciones;
using FireForce.Shared.DTOs.Comunicaciones;
using FireForce.Shared.DTOs.Selectores;
using FireForce.Shared.Enums.Discriminadores;
using FireForce.Shared.Resultados;
using FireForce.Shared.Services;
using FireForce.Shared.Validacion;
using Microsoft.EntityFrameworkCore;

namespace FireForce.Core.Services.Comunicaciones
{
    /// <inheritdoc cref="IComunicacionService"/>
    public class ComunicacionService : IComunicacionService
    {
        private readonly IDbContextFactory<BomberosDbContext> _fabrica;
        private readonly IUsuarioActual _usuarioActual;
        private readonly ILogger<ComunicacionService> _logger;

        public ComunicacionService(IDbContextFactory<BomberosDbContext> fabrica, IUsuarioActual usuarioActual, ILogger<ComunicacionService> logger)
        {
            _fabrica = fabrica;
            _usuarioActual = usuarioActual;
            _logger = logger;
        }

        public async Task<IReadOnlyList<ComunicacionParaLista>> ObtenerTodasAsync()
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            return await context.Comunicacion
                .AsNoTracking()
                .OrderBy(c => c.NroEquipo)
                .Select(c => new ComunicacionParaLista(
                    c.ComunicacionId,
                    c.NroEquipo,
                    c.Marca,
                    c.Modelo,
                    c.NroSerie,
                    c.Estado,
                    c.Bombero == null ? null : c.Bombero.FichaId,
                    c.Bombero == null ? null : c.Bombero.NumeroLegajo,
                    c.Bombero == null ? null : c.Bombero.Usuario.Apellido + ", " + c.Bombero.Usuario.Nombre,
                    c.Movil == null ? null : c.Movil.VehiculoId,
                    c.Movil == null ? null : c.Movil.NumeroMovil))
                .ToListAsync();
        }

        public async Task<Resultado<DatosDeComunicacion>> ObtenerParaEditarAsync(int id)
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            var datos = await context.Comunicacion
                .AsNoTracking()
                .Where(c => c.ComunicacionId == id)
                .Select(c => new DatosDeComunicacion
                {
                    NroEquipo = c.NroEquipo,
                    Marca = c.Marca,
                    Modelo = c.Modelo,
                    NroSerie = c.NroSerie,
                    Estado = c.Estado,
                    Asignacion = c.Bombero != null ? AsignacionDeEquipo.Bombero
                        : c.Movil != null ? AsignacionDeEquipo.Movil
                        : AsignacionDeEquipo.Ninguna,
                    BomberoId = c.Bombero == null ? null : c.Bombero.FichaId,
                    MovilId = c.Movil == null ? null : c.Movil.VehiculoId,
                })
                .FirstOrDefaultAsync();

            return datos is null ? NoEncontrada() : Resultado.ConValor(datos);
        }

        public async Task<OpcionesDeAsignacion> ObtenerOpcionesDeAsignacionAsync(int? id)
        {
            await using var context = await _fabrica.CreateDbContextAsync();

            var bomberos = await context.Bomberos
                .AsNoTracking()
                .Where(b => b.EquipoId == null || b.EquipoId == id)
                .OrderBy(b => b.Usuario.Apellido)
                .ThenBy(b => b.Usuario.Nombre)
                .Select(b => new BomberoParaSelector(b.FichaId, b.NumeroLegajo, b.Usuario.Nombre, b.Usuario.Apellido, b.Grado, b.Estado))
                .ToListAsync();

            var moviles = await context.Moviles
                .AsNoTracking()
                .Where(m => m.EquipoId == null || m.EquipoId == id)
                .OrderBy(m => m.NumeroMovil)
                .Select(m => new MovilParaSelector(m.VehiculoId, m.NumeroMovil ?? string.Empty, TipoVehiculo.Movil, m.Estado))
                .ToListAsync();

            return new OpcionesDeAsignacion(bomberos, moviles);
        }

        public async Task<Resultado<int>> AgregarAsync(DatosDeComunicacion datos)
        {
            ArgumentNullException.ThrowIfNull(datos);

            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            await using var context = await _fabrica.CreateDbContextAsync();
            await using var transaccion = await context.Database.BeginTransactionAsync();

            var numero = datos.NroEquipo!.Trim();
            if (await context.Comunicacion.AnyAsync(c => c.NroEquipo == numero))
                return NumeroRepetido(numero);

            var comunicacion = new Comunicacion();
            Volcar(comunicacion, datos, numero);
            context.Comunicacion.Add(comunicacion);
            if (!await GuardarAsync(context))
                return NumeroRepetido(numero);

            // Un equipo nuevo no está asignado a nadie: no hay nada que quitar antes de asignarlo.
            if (await AsignarAsync(context, comunicacion.ComunicacionId, datos) is { } problema)
                return problema;

            await transaccion.CommitAsync();
            await RegistrarAutoriaAsync("dio de alta", comunicacion.ComunicacionId);
            return Resultado.ConValor(comunicacion.ComunicacionId);
        }

        public async Task<Resultado> EditarAsync(int id, DatosDeComunicacion datos)
        {
            ArgumentNullException.ThrowIfNull(datos);

            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            await using var context = await _fabrica.CreateDbContextAsync();
            await using var transaccion = await context.Database.BeginTransactionAsync();

            if (!await BloquearComunicacionAsync(context, id))
                return NoEncontrada();

            var comunicacion = await context.Comunicacion.FirstAsync(c => c.ComunicacionId == id);
            var numero = datos.NroEquipo!.Trim();
            if (await context.Comunicacion.AnyAsync(c => c.NroEquipo == numero && c.ComunicacionId != id))
                return NumeroRepetido(numero);

            Volcar(comunicacion, datos, numero);
            if (!await GuardarAsync(context))
                return NumeroRepetido(numero);

            await QuitarAsignacionAsync(context, id);
            if (await AsignarAsync(context, id, datos) is { } problema)
                return problema;

            await transaccion.CommitAsync();
            await RegistrarAutoriaAsync("editó", id);
            return Resultado.Ok();
        }

        public async Task<Resultado> EliminarAsync(int id)
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            await using var transaccion = await context.Database.BeginTransactionAsync();

            if (!await BloquearComunicacionAsync(context, id))
                return NoEncontrada();

            var comunicacion = await context.Comunicacion.FirstAsync(c => c.ComunicacionId == id);

            // La base deja sin equipo al bombero o al móvil (SET NULL); se hace explícito para no
            // depender de que el contexto tenga cargada la relación.
            await QuitarAsignacionAsync(context, id);
            context.Comunicacion.Remove(comunicacion);
            await context.SaveChangesAsync();

            await transaccion.CommitAsync();
            await RegistrarAutoriaAsync("eliminó", id);
            return Resultado.Ok();
        }

        public async Task<Resultado> DesasignarAsync(int id)
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            await using var transaccion = await context.Database.BeginTransactionAsync();

            if (!await BloquearComunicacionAsync(context, id))
                return NoEncontrada();

            if (await QuitarAsignacionAsync(context, id) == 0)
                return Problema.ReglaDeNegocio(CodigosDeComunicaciones.SinAsignar, "El equipo no está asignado a nadie.");

            await transaccion.CommitAsync();
            await RegistrarAutoriaAsync("desasignó", id);
            return Resultado.Ok();
        }

        private static void Volcar(Comunicacion comunicacion, DatosDeComunicacion datos, string numero)
        {
            comunicacion.NroEquipo = numero;
            comunicacion.Marca = Limpiar(datos.Marca);
            comunicacion.Modelo = Limpiar(datos.Modelo);
            comunicacion.NroSerie = Limpiar(datos.NroSerie);
            comunicacion.Estado = datos.Estado!.Value;
        }

        /// <summary>
        /// Asigna el equipo, que no está asignado a nadie, al bombero o al móvil elegido, que no
        /// puede tener otro equipo.
        /// </summary>
        private static async Task<Problema?> AsignarAsync(BomberosDbContext context, int id, DatosDeComunicacion datos)
        {
            switch (datos.Asignacion)
            {
                case AsignacionDeEquipo.Bombero:
                    if (!await context.Bomberos.AnyAsync(b => b.FichaId == datos.BomberoId))
                        return Problema.ReglaDeNegocio(CodigosDeComunicaciones.BomberoInexistente, "El bombero elegido ya no existe.", nameof(DatosDeComunicacion.BomberoId));

                    // Solo si no tiene otro equipo: la condición va en el UPDATE, así dos equipos
                    // asignados a la vez al mismo bombero no se pisan.
                    var bomberos = await context.Bomberos
                        .IgnoreAutoIncludes()
                        .Where(b => b.FichaId == datos.BomberoId && b.EquipoId == null)
                        .ExecuteUpdateAsync(s => s.SetProperty(b => b.EquipoId, id));
                    if (bomberos == 0)
                        return Problema.Conflicto(CodigosDeComunicaciones.BomberoConOtroEquipo, "El bombero elegido ya tiene otro equipo asignado.", nameof(DatosDeComunicacion.BomberoId));
                    break;

                case AsignacionDeEquipo.Movil:
                    if (!await context.Moviles.AnyAsync(m => m.VehiculoId == datos.MovilId))
                        return Problema.ReglaDeNegocio(CodigosDeComunicaciones.MovilInexistente, "El móvil elegido ya no existe.", nameof(DatosDeComunicacion.MovilId));

                    var moviles = await context.Moviles
                        .Where(m => m.VehiculoId == datos.MovilId && m.EquipoId == null)
                        .ExecuteUpdateAsync(s => s.SetProperty(m => m.EquipoId, id));
                    if (moviles == 0)
                        return Problema.Conflicto(CodigosDeComunicaciones.MovilConOtroEquipo, "El móvil elegido ya tiene otro equipo asignado.", nameof(DatosDeComunicacion.MovilId));
                    break;
            }

            return null;
        }

        /// <summary>
        /// Bloquea la fila del equipo hasta el fin de la transacción, así las operaciones sobre el
        /// mismo equipo se hacen de a una y siempre en el mismo orden (equipo, fichas, vehículos).
        /// Devuelve <c>false</c> si no existe.
        /// </summary>
        private static async Task<bool> BloquearComunicacionAsync(BomberosDbContext context, int id)
        {
            var filas = await context.Database
                .SqlQuery<int>($"SELECT ComunicacionId AS Value FROM Comunicacion WHERE ComunicacionId = {id} FOR UPDATE")
                .ToListAsync();
            return filas.Count > 0;
        }

        /// <summary>Quita el equipo del bombero y del móvil que lo tengan. Devuelve cuántos tenía.</summary>
        private static async Task<int> QuitarAsignacionAsync(BomberosDbContext context, int id)
        {
            var bomberos = await context.Bomberos
                .IgnoreAutoIncludes()
                .Where(b => b.EquipoId == id)
                .ExecuteUpdateAsync(s => s.SetProperty(b => b.EquipoId, (int?)null));
            var moviles = await context.Moviles
                .Where(m => m.EquipoId == id)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.EquipoId, (int?)null));
            return bomberos + moviles;
        }

        /// <summary>
        /// Guarda los cambios. Devuelve <c>false</c> si el índice único del número de equipo
        /// rechazó el guardado: otra operación cargó el mismo número entre la comprobación y el
        /// guardado.
        /// </summary>
        private static async Task<bool> GuardarAsync(BomberosDbContext context)
        {
            try
            {
                await context.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateException ex) when (ErroresDeBase.EsValorRepetido(ex))
            {
                return false;
            }
        }

        private static string? Limpiar(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();

        // La entidad no tiene columna de autor: quién hizo el cambio queda en el registro.
        private async Task RegistrarAutoriaAsync(string accion, int comunicacionId)
        {
            var actor = await _usuarioActual.ObtenerAsync();
            _logger.LogInformation("El usuario {Actor} {Accion} el equipo de comunicación {ComunicacionId}.", actor?.UsuarioId, accion, comunicacionId);
        }

        private static Problema NoEncontrada() =>
            Problema.NoEncontrado(CodigosDeComunicaciones.NoEncontrada, "No se encontró el equipo de comunicación.");

        private static Problema NumeroRepetido(string numero) =>
            Problema.Conflicto(CodigosDeComunicaciones.NumeroRepetido, $"Ya hay un equipo con el número \"{numero}\".", nameof(DatosDeComunicacion.NroEquipo));
    }
}
