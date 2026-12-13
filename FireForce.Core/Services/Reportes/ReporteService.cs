using FireForce.Data;
using FireForce.Shared.DTOs.Reportes;
using FireForce.Shared.Services;
using Microsoft.EntityFrameworkCore;

namespace FireForce.Core.Services.Reportes
{
    /// <inheritdoc cref="IReporteService"/>
    public class ReporteService : IReporteService
    {
        private readonly IDbContextFactory<BomberosDbContext> _fabrica;

        public ReporteService(IDbContextFactory<BomberosDbContext> fabrica)
        {
            _fabrica = fabrica;
        }

        public async Task<IReadOnlyList<ChoferParaReporte>> ObtenerChoferesAsync(FiltroDeChoferes? filtro = null)
        {
            await using var context = await _fabrica.CreateDbContextAsync();

            var consulta = context.Bomberos.AsNoTracking().Where(b => b.Chofer);

            // Las fechas del filtro son días completos: "hasta" incluye todo ese día.
            if (filtro?.VencimientoDesde is DateOnly desde)
            {
                var inicio = desde.ToDateTime(TimeOnly.MinValue);
                consulta = consulta.Where(b => b.VencimientoRegistro != null && b.VencimientoRegistro >= inicio);
            }
            if (filtro?.VencimientoHasta is DateOnly hasta)
            {
                consulta = consulta.Where(b => b.VencimientoRegistro != null);
                // El último día posible no tiene día siguiente: en ese caso no hay límite superior.
                if (hasta < DateOnly.MaxValue)
                {
                    var finExclusivo = hasta.AddDays(1).ToDateTime(TimeOnly.MinValue);
                    consulta = consulta.Where(b => b.VencimientoRegistro < finExclusivo);
                }
            }

            var filas = await consulta
                .OrderBy(b => b.NumeroLegajo)
                .Select(b => new
                {
                    b.NumeroLegajo,
                    b.Usuario.Nombre,
                    b.Usuario.Apellido,
                    b.Dotacion,
                    b.VencimientoRegistro,
                    TelefonoCel = b.Usuario.Contacto != null ? b.Usuario.Contacto.TelefonoCel : null,
                    TelefonoLaboral = b.Usuario.Contacto != null ? b.Usuario.Contacto.TelefonoLaboral : null
                })
                .ToListAsync();

            return filas
                .Select(f => new ChoferParaReporte(f.NumeroLegajo, f.Nombre, f.Apellido, (int)f.Dotacion, f.VencimientoRegistro, f.TelefonoCel, f.TelefonoLaboral))
                .ToList();
        }

        public async Task<IReadOnlyList<BomberoParaHistorial>> ObtenerHistorialDeBomberosAsync()
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            return await context.Bomberos
                .AsNoTracking()
                .OrderBy(b => b.NumeroLegajo)
                .Select(b => new BomberoParaHistorial(
                    b.NumeroLegajo,
                    b.Usuario.Nombre,
                    b.Usuario.Apellido,
                    b.Grado,
                    b.Usuario.Direccion,
                    b.Usuario.Contacto != null ? b.Usuario.Contacto.TelefonoCel : null,
                    b.Usuario.Contacto != null ? b.Usuario.Contacto.TelefonoLaboral : null,
                    b.Usuario.Contacto != null ? b.Usuario.Contacto.Email : null))
                .ToListAsync();
        }

        public async Task<IReadOnlyList<MovilEnSalidaParaHistorial>> ObtenerHistorialDeMovilesAsync()
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            return await context.MovilesSalida
                .AsNoTracking()
                .OrderBy(m => m.MovilSalidaId)
                .Select(m => new MovilEnSalidaParaHistorial(m.Movil.NumeroMovil ?? string.Empty, m.KmLlegada, m.CargoCombustible))
                .ToListAsync();
        }
    }
}
