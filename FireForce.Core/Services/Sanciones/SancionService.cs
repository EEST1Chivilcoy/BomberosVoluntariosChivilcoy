using FireForce.Client.Services;
using FireForce.Data;
using FireForce.Data.Models.Fichas.Componentes;
using FireForce.Shared.DTOs.Sanciones;
using FireForce.Shared.Enums;
using FireForce.Shared.Resultados;
using FireForce.Shared.Services;
using FireForce.Shared.Validacion;
using Microsoft.EntityFrameworkCore;

namespace FireForce.Core.Services.Sanciones
{
    /// <inheritdoc cref="ISancionService"/>
    public class SancionService : ISancionService
    {
        private readonly IDbContextFactory<BomberosDbContext> _fabrica;
        private readonly IUsuarioActual _usuarioActual;
        private readonly ILogger<SancionService> _logger;

        public SancionService(IDbContextFactory<BomberosDbContext> fabrica, IUsuarioActual usuarioActual, ILogger<SancionService> logger)
        {
            _fabrica = fabrica;
            _usuarioActual = usuarioActual;
            _logger = logger;
        }

        public async Task<IReadOnlyList<SancionParaLista>> ObtenerTodasAsync()
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            var filas = await context.Sanciones
                .AsNoTracking()
                .OrderByDescending(s => s.FechaDesde)
                .ThenByDescending(s => s.SancionId)
                .Select(s => new
                {
                    s.SancionId,
                    s.BomberoId,
                    s.PersonalSancionado.NumeroLegajo,
                    s.PersonalSancionado.Usuario.Apellido,
                    s.PersonalSancionado.Usuario.Nombre,
                    s.TipoSancion,
                    s.SacionArea,
                    s.FechaDesde,
                    s.FechaHasta,
                    s.DescripcionSancion,
                })
                .ToListAsync();

            return filas
                .Select(s =>
                {
                    // Solo el tipo Sanción dura un período; los demás son de un día.
                    var conPeriodo = s.TipoSancion == TipoSancion.Sancion;
                    // El formulario anterior no controlaba el orden de las fechas: sin duración negativa.
                    var diasValidos = conPeriodo && s.FechaHasta >= s.FechaDesde;
                    return new SancionParaLista(
                        s.SancionId,
                        s.BomberoId,
                        s.NumeroLegajo,
                        $"{s.Apellido}, {s.Nombre}",
                        s.TipoSancion,
                        s.SacionArea,
                        s.FechaDesde,
                        conPeriodo ? s.FechaHasta : null,
                        diasValidos ? s.FechaHasta.DayNumber - s.FechaDesde.DayNumber + 1 : null,
                        s.DescripcionSancion);
                })
                .ToList();
        }

        public async Task<Resultado<int>> RegistrarAsync(DatosDeSancion datos)
        {
            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            await using var context = await _fabrica.CreateDbContextAsync();

            var bombero = await context.Bomberos
                .IgnoreAutoIncludes()
                .SingleOrDefaultAsync(b => b.FichaId == datos.BomberoId);
            if (bombero is null)
                return Problema.ReglaDeNegocio(CodigosDeSanciones.BomberoInexistente, "El bombero elegido ya no existe.", nameof(DatosDeSancion.BomberoId));

            var tipo = datos.Tipo!.Value;
            var desde = datos.FechaDesde!.Value;
            var sancion = new Sancion
            {
                BomberoId = bombero.FichaId,
                TipoSancion = tipo,
                SacionArea = datos.Area!.Value,
                FechaDesde = desde,
                // La columna no admite vacío: los tipos que no duran un período terminan el mismo día.
                FechaHasta = tipo == TipoSancion.Sancion ? datos.FechaHasta!.Value : desde,
                DescripcionSancion = string.IsNullOrWhiteSpace(datos.Descripcion) ? null : datos.Descripcion.Trim(),
            };
            context.Sanciones.Add(sancion);

            var advertencias = new List<Advertencia>();
            // Una baja por fallecimiento ya es definitiva: no se reemplaza por una baja común.
            if (tipo == TipoSancion.Baja && bombero.Estado is not (EstadoBombero.Baja or EstadoBombero.BajaPorFallecimiento))
            {
                bombero.Estado = EstadoBombero.Baja;
                advertencias.Add(new Advertencia(
                    CodigosDeSanciones.BomberoDadoDeBaja,
                    "El bombero pasó a estado Baja. Su acceso al sistema no cambió: si corresponde, deshabilitalo en Usuarios."));
            }

            await context.SaveChangesAsync();

            var actor = await _usuarioActual.ObtenerAsync();
            _logger.LogInformation("El usuario {Actor} registró la sanción {SancionId} ({Tipo}) del bombero {BomberoId}.",
                actor?.UsuarioId, sancion.SancionId, tipo, bombero.FichaId);

            return Resultado.ConValor(sancion.SancionId, advertencias);
        }
    }
}
