using FireForce.Client.Services;
using FireForce.Data;
using FireForce.Data.Models.Fichas.Componentes;
using FireForce.Shared.DTOs.Licencias;
using FireForce.Shared.Enums;
using FireForce.Shared.Resultados;
using FireForce.Shared.Services;
using FireForce.Shared.Validacion;
using Microsoft.EntityFrameworkCore;

namespace FireForce.Core.Services.Licencias
{
    /// <inheritdoc cref="ILicenciaService"/>
    public class LicenciaService : ILicenciaService
    {
        private readonly IDbContextFactory<BomberosDbContext> _fabrica;
        private readonly IUsuarioActual _usuarioActual;
        private readonly ILogger<LicenciaService> _logger;

        public LicenciaService(IDbContextFactory<BomberosDbContext> fabrica, IUsuarioActual usuarioActual, ILogger<LicenciaService> logger)
        {
            _fabrica = fabrica;
            _usuarioActual = usuarioActual;
            _logger = logger;
        }

        public async Task<IReadOnlyList<LicenciaParaLista>> ObtenerTodasAsync()
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            await RechazarPendientesVencidasAsync(context, DateTime.Today);

            var filas = await context.Licencias
                .AsNoTracking()
                .OrderByDescending(l => l.Desde)
                .ThenByDescending(l => l.LicenciaId)
                .Select(l => new
                {
                    l.LicenciaId,
                    l.BomberoId,
                    l.BomberoAfectado.NumeroLegajo,
                    l.BomberoAfectado.Usuario.Apellido,
                    l.BomberoAfectado.Usuario.Nombre,
                    l.TipoLicencia,
                    l.EstadoLicencia,
                    l.Desde,
                    l.Hasta,
                    l.Descripcion,
                    l.RazonRechazo,
                })
                .ToListAsync();

            return filas
                .Select(l =>
                {
                    var desde = DateOnly.FromDateTime(l.Desde);
                    var hasta = DateOnly.FromDateTime(l.Hasta);
                    return new LicenciaParaLista(
                        l.LicenciaId,
                        l.BomberoId,
                        l.NumeroLegajo,
                        $"{l.Apellido}, {l.Nombre}",
                        l.TipoLicencia,
                        l.EstadoLicencia,
                        desde,
                        hasta,
                        // Una licencia con las fechas invertidas, si la hubiera, no muestra días negativos.
                        Math.Max(hasta.DayNumber - desde.DayNumber + 1, 0),
                        l.Descripcion,
                        string.IsNullOrWhiteSpace(l.RazonRechazo) ? null : l.RazonRechazo);
                })
                .ToList();
        }

        public async Task<Resultado<int>> RegistrarAsync(DatosDeLicencia datos)
        {
            ArgumentNullException.ThrowIfNull(datos);

            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            var desde = datos.Desde!.Value;
            if (desde < DateOnly.FromDateTime(DateTime.Today))
                return Problema.ReglaDeNegocio(CodigosDeLicencias.InicioPasado,
                    "La fecha de inicio no puede ser anterior a hoy.", nameof(DatosDeLicencia.Desde));

            await using var context = await _fabrica.CreateDbContextAsync();

            var bomberoExiste = await context.Bomberos
                .IgnoreAutoIncludes()
                .AnyAsync(b => b.FichaId == datos.BomberoId);
            if (!bomberoExiste)
                return Problema.ReglaDeNegocio(CodigosDeLicencias.BomberoInexistente,
                    "El bombero elegido ya no existe.", nameof(DatosDeLicencia.BomberoId));

            var licencia = new Licencia
            {
                BomberoId = datos.BomberoId!.Value,
                TipoLicencia = datos.Tipo!.Value,
                Desde = desde.ToDateTime(TimeOnly.MinValue),
                Hasta = datos.Hasta!.Value.ToDateTime(TimeOnly.MinValue),
                Descripcion = string.IsNullOrWhiteSpace(datos.Descripcion) ? null : datos.Descripcion.Trim(),
                EstadoLicencia = TipoEstadoLicencia.Pendiente,
            };
            context.Licencias.Add(licencia);
            await context.SaveChangesAsync();

            var actor = await _usuarioActual.ObtenerAsync();
            _logger.LogInformation("El usuario {Actor} registró la licencia {LicenciaId} ({Tipo}) del bombero {BomberoId}.",
                actor?.UsuarioId, licencia.LicenciaId, licencia.TipoLicencia, licencia.BomberoId);

            return Resultado.ConValor(licencia.LicenciaId);
        }

        public Task<Resultado> AprobarAsync(int licenciaId) =>
            ResolverAsync(licenciaId, TipoEstadoLicencia.Aprobada, motivo: null);

        public async Task<Resultado> RechazarAsync(int licenciaId, DatosDeRechazoDeLicencia datos)
        {
            ArgumentNullException.ThrowIfNull(datos);

            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            return await ResolverAsync(licenciaId, TipoEstadoLicencia.Rechazada, datos.Motivo!.Trim());
        }

        /// <summary>
        /// Pasa una licencia pendiente a <paramref name="estadoNuevo"/>. La actualización está
        /// condicionada a que siga pendiente: si otra persona la resolvió mientras tanto, no cambia
        /// ninguna fila y se devuelve un conflicto.
        /// </summary>
        private async Task<Resultado> ResolverAsync(int licenciaId, TipoEstadoLicencia estadoNuevo, string? motivo)
        {
            await using var context = await _fabrica.CreateDbContextAsync();

            // Una pendiente que ya empezó se rechaza sola: no se puede aprobar. La misma fecha va
            // en la condición de abajo, así un cambio de día entre las dos sentencias no aprueba
            // una licencia vencida.
            var hoy = DateTime.Today;
            await RechazarPendientesVencidasAsync(context, hoy);

            var actualizadas = await context.Licencias
                .Where(l => l.LicenciaId == licenciaId
                    && l.EstadoLicencia == TipoEstadoLicencia.Pendiente
                    && l.Desde >= hoy)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(l => l.EstadoLicencia, estadoNuevo)
                    .SetProperty(l => l.RazonRechazo, motivo));

            if (actualizadas == 0)
            {
                var existe = await context.Licencias.AnyAsync(l => l.LicenciaId == licenciaId);
                return existe
                    ? Problema.Conflicto(CodigosDeLicencias.YaResuelta,
                        "La licencia ya no está pendiente: se aprobó o se rechazó mientras tanto, o venció sin aprobarse.")
                    : Problema.NoEncontrado(CodigosDeLicencias.NoEncontrada, "La licencia ya no existe.");
            }

            var actor = await _usuarioActual.ObtenerAsync();
            _logger.LogInformation("El usuario {Actor} pasó la licencia {LicenciaId} a {Estado}.",
                actor?.UsuarioId, licenciaId, estadoNuevo);

            return Resultado.Ok();
        }

        /// <summary>
        /// Rechaza las licencias pendientes cuyo primer día ya pasó, como hacía el servicio
        /// anterior al listarlas. No les carga un motivo.
        /// </summary>
        private async Task RechazarPendientesVencidasAsync(BomberosDbContext context, DateTime hoy)
        {
            var rechazadas = await context.Licencias
                .Where(l => l.EstadoLicencia == TipoEstadoLicencia.Pendiente && l.Desde < hoy)
                .ExecuteUpdateAsync(s => s.SetProperty(l => l.EstadoLicencia, TipoEstadoLicencia.Rechazada));

            if (rechazadas > 0)
                _logger.LogInformation("Se rechazaron {Cantidad} licencias pendientes que ya habían empezado.", rechazadas);
        }
    }
}
