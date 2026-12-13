using FireForce.Core.Services.Comun;
using FireForce.Data;
using FireForce.Data.Models.Socios.Componentes.Pagos;
using FireForce.Shared.DTOs.Socios;
using FireForce.Shared.Enums.Discriminadores;
using FireForce.Shared.Enums.Socios;
using FireForce.Shared.Resultados;
using FireForce.Shared.Services;
using FireForce.Shared.Validacion;
using Microsoft.EntityFrameworkCore;

namespace FireForce.Core.Services.Socios
{
    /// <inheritdoc cref="IPagoService"/>
    /// <remarks>
    /// Quién confirma o rechaza un pago queda solo en el registro: la columna para guardarlo llega
    /// en la tanda de esquema (sección 2.1 del plan).
    /// </remarks>
    public class PagoService : IPagoService
    {
        private readonly IDbContextFactory<BomberosDbContext> _fabrica;
        private readonly IUsuarioActual _usuarioActual;
        private readonly ILogger<PagoService> _logger;

        public PagoService(IDbContextFactory<BomberosDbContext> fabrica, IUsuarioActual usuarioActual, ILogger<PagoService> logger)
        {
            _fabrica = fabrica;
            _usuarioActual = usuarioActual;
            _logger = logger;
        }

        public async Task<IReadOnlyList<PagoParaLista>> BuscarAsync(DateTime? desde, DateTime? hasta, string? texto)
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            var consulta = context.PagoSocio.AsNoTracking();

            if (desde is DateTime d)
            {
                var inicio = d.Date;
                consulta = consulta.Where(p => p.Fecha >= inicio);
            }
            if (hasta is DateTime h)
            {
                var finExclusivo = h.Date.AddDays(1);
                consulta = consulta.Where(p => p.Fecha < finExclusivo);
            }
            if (!string.IsNullOrWhiteSpace(texto))
            {
                var termino = texto.Trim().ToLower();
                consulta = consulta.Where(p =>
                    ((p.Socio.Nombre ?? "") + " " + (p.Socio.Apellido ?? "")).ToLower().Contains(termino) ||
                    p.Socio.NroSocio.ToString().Contains(termino));
            }

            return await ParaListaAsync(consulta.OrderByDescending(p => p.Fecha));
        }

        public async Task<IReadOnlyList<PagoParaLista>> ObtenerPendientesAsync()
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            return await ParaListaAsync(context.PagoSocio.AsNoTracking()
                .Where(p => p.Estado == EstadoPago.PendienteAConfirmar)
                .OrderBy(p => p.Fecha));
        }

        public async Task<int> ContarPendientesAsync()
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            return await context.PagoSocio.CountAsync(p => p.Estado == EstadoPago.PendienteAConfirmar);
        }

        public async Task<IReadOnlyList<CobradorParaSelector>> ObtenerCobradoresAsync()
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            return await context.Cobradores
                .AsNoTracking()
                .OrderBy(c => c.Usuario.Apellido)
                .ThenBy(c => c.Usuario.Nombre)
                .Select(c => new CobradorParaSelector(c.FichaId, c.Usuario.Nombre + " " + c.Usuario.Apellido))
                .ToListAsync();
        }

        public async Task<Resultado<int>> RegistrarAsync(DatosDePago datos)
        {
            ArgumentNullException.ThrowIfNull(datos);

            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            await using var context = await _fabrica.CreateDbContextAsync();

            if (!await context.Cobradores.AnyAsync(c => c.FichaId == datos.CobradorId))
                return CobradorInexistente();

            return await GuardarAsync(context, datos.SocioId!.Value, datos.CobradorId!.Value,
                datos.Monto!.Value, datos.Fecha!.Value, datos.Observaciones, nameof(DatosDePago.SocioId));
        }

        public async Task<Resultado<int>> RegistrarEnCobranzaAsync(DatosDePagoDeCobranza datos)
        {
            ArgumentNullException.ThrowIfNull(datos);

            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            // El pago es de quien lo cobra: la ficha de cobrador de la sesión, nunca un dato de la pantalla.
            var actor = await _usuarioActual.ObtenerAsync();
            var cobrador = actor?.Fichas.FirstOrDefault(f => f.Tipo == TipoFicha.Cobrador);
            if (cobrador is null)
                return Problema.ReglaDeNegocio(CodigosDeSocios.SinFichaDeCobrador,
                    "Para registrar un pago en Cobranza hace falta tener una ficha de cobrador. Un administrador la carga en Usuarios.");

            await using var context = await _fabrica.CreateDbContextAsync();
            return await GuardarAsync(context, datos.SocioId!.Value, cobrador.FichaId,
                datos.Monto!.Value, datos.Fecha!.Value, datos.Observaciones, nameof(DatosDePagoDeCobranza.SocioId));
        }

        public Task<Resultado> ConfirmarAsync(int pagoId) =>
            ResolverAsync(pagoId, EstadoPago.Confirmado, razon: null);

        public async Task<Resultado> RechazarAsync(int pagoId, DatosDeRechazo datos)
        {
            ArgumentNullException.ThrowIfNull(datos);

            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            return await ResolverAsync(pagoId, EstadoPago.Rechazado, datos.Razon!.Trim());
        }

        /// <summary>
        /// Pasa un pago pendiente a confirmado o rechazado. La actualización se condiciona a que siga
        /// pendiente, así dos personas no resuelven el mismo pago dos veces.
        /// </summary>
        private async Task<Resultado> ResolverAsync(int pagoId, EstadoPago estado, string? razon)
        {
            // Quién lo resuelve sale de la sesión. Sin autor no se resuelve: el registro tiene que
            // quedar completo.
            var actor = await _usuarioActual.ObtenerAsync();
            if (actor is null)
                return Problema.SinPermiso(CodigosDeSocios.SinUsuario,
                    "No se pudo saber quién está usando el sistema. Volvé a ingresar y probá de nuevo.");

            await using var context = await _fabrica.CreateDbContextAsync();
            var ahora = DateTime.UtcNow;

            var pendiente = context.PagoSocio
                .Where(p => p.Id == pagoId && p.Estado == EstadoPago.PendienteAConfirmar);
            var actualizados = estado == EstadoPago.Rechazado
                ? await pendiente.ExecuteUpdateAsync(s => s
                    .SetProperty(p => p.Estado, estado)
                    .SetProperty(p => p.FechaConfirmadoORechazado, ahora)
                    .SetProperty(p => p.ResueltoPorUsuarioId, actor.UsuarioId)
                    .SetProperty(p => p.RazonRechazo, razon))
                : await pendiente.ExecuteUpdateAsync(s => s
                    .SetProperty(p => p.Estado, estado)
                    .SetProperty(p => p.FechaConfirmadoORechazado, ahora)
                    .SetProperty(p => p.ResueltoPorUsuarioId, actor.UsuarioId));

            if (actualizados == 0)
            {
                if (!await context.PagoSocio.AnyAsync(p => p.Id == pagoId))
                    return Problema.NoEncontrado(CodigosDeSocios.PagoNoEncontrado, "No se encontró el pago.");
                return Problema.Conflicto(CodigosDeSocios.PagoYaResuelto,
                    "El pago ya no está pendiente: otra persona lo confirmó o lo rechazó. Recargá la lista.");
            }

            _logger.LogInformation("El usuario {Actor} dejó el pago {PagoId} en estado {Estado}.", actor.UsuarioId, pagoId, estado);
            return Resultado.Ok();
        }

        private async Task<Resultado<int>> GuardarAsync(BomberosDbContext context, int socioId, int cobradorId,
            double monto, DateTime fecha, string? observaciones, string campoDelSocio)
        {
            if (!await context.Socios.AnyAsync(s => s.Id == socioId))
                return SocioInexistente(campoDelSocio);

            var pago = new PagoEfectivo
            {
                SocioId = socioId,
                CobradorId = cobradorId,
                Monto = monto,
                Fecha = fecha,
                Estado = EstadoPago.PendienteAConfirmar,
                Tipo = TipoPagoSocio.Efectivo,
                Observaciones = string.IsNullOrWhiteSpace(observaciones) ? null : observaciones.Trim(),
            };
            context.PagoSocio.Add(pago);

            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ErroresDeBase.EsReferenciaInexistente(ex))
            {
                // El socio o el cobrador se borró entre la comprobación y el guardado.
                await using var otro = await _fabrica.CreateDbContextAsync();
                if (!await otro.Socios.AnyAsync(s => s.Id == socioId))
                    return SocioInexistente(campoDelSocio);
                return CobradorInexistente();
            }

            var actor = await _usuarioActual.ObtenerAsync();
            _logger.LogInformation("El usuario {Actor} registró el pago {PagoId} del socio {SocioId}.", actor?.UsuarioId, pago.Id, socioId);
            return Resultado.ConValor(pago.Id);
        }

        private static async Task<IReadOnlyList<PagoParaLista>> ParaListaAsync(IQueryable<PagoSocio> consulta)
        {
            // Ordenado antes de proyectar; un orden sobre el record no se traduce a SQL.
            return await consulta
                .Select(p => new PagoParaLista
                {
                    Id = p.Id,
                    SocioId = p.SocioId,
                    NombreSocio = ((p.Socio.Nombre ?? "") + " " + (p.Socio.Apellido ?? "")).Trim(),
                    NumeroSocio = p.Socio.NroSocio,
                    Fecha = p.Fecha,
                    FechaConfirmadoORechazado = p.FechaConfirmadoORechazado,
                    RazonRechazo = p.RazonRechazo,
                    Monto = p.Monto,
                    Tipo = p.Tipo,
                    Estado = p.Estado,
                    NombreCobrador = p is PagoEfectivo && ((PagoEfectivo)p).Cobrador != null
                        ? (((PagoEfectivo)p).Cobrador!.Usuario.Nombre + " " + ((PagoEfectivo)p).Cobrador!.Usuario.Apellido).Trim()
                        : null,
                    Observaciones = p is PagoEfectivo ? ((PagoEfectivo)p).Observaciones : null,
                })
                .ToListAsync();
        }

        private static Problema SocioInexistente(string campo) =>
            Problema.ReglaDeNegocio(CodigosDeSocios.NoEncontrado, "El socio elegido no existe.", campo);

        private static Problema CobradorInexistente() =>
            Problema.ReglaDeNegocio(CodigosDeSocios.CobradorInexistente, "El cobrador elegido no existe.", nameof(DatosDePago.CobradorId));
    }
}
