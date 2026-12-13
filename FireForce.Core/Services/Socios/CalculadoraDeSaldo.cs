using FireForce.Data;
using FireForce.Data.Models.Socios.Componentes;
using FireForce.Shared.Enums.Socios;
using Microsoft.EntityFrameworkCore;

namespace FireForce.Core.Services.Socios
{
    /// <summary>
    /// El saldo de los socios que muestra Cobranza: pagos confirmados menos cuotas adeudadas.
    /// </summary>
    /// <remarks>
    /// Es el cálculo de <c>SaldoSocioService.CalcularSaldosMasivoAsync</c>, copiado sin cambios: se
    /// hizo de apuro y sin revisión, y se revisa completo en otra etapa (sección 6 del plan). No lo
    /// corrijas acá de pasada. Lee la base con el contexto que le pasa el servicio.
    /// </remarks>
    internal static class CalculadoraDeSaldo
    {
        public static async Task<Dictionary<int, decimal>> CalcularSaldosAsync(BomberosDbContext context, List<int> socioIds)
        {
            var saldos = new Dictionary<int, decimal>();
            if (socioIds == null || !socioIds.Any()) return saldos;

            var periodosActivosMasivo = (await context.HistorialSocios
                    .OfType<MovimientoCambioEstado>()
                    .Where(h => socioIds.Contains(h.SocioId) && h.Estado == TipoEstadoSocio.Activo)
                    .OrderBy(h => h.FechaDesde)
                    .AsNoTracking()
                    .ToListAsync())
                .GroupBy(h => h.SocioId)
                .ToDictionary(g => g.Key, g => g.ToList());

            var historialCuotasMasivo = (await context.HistorialSocios
                    .OfType<MovimientoCambioCuota>()
                    .Where(h => socioIds.Contains(h.SocioId))
                    .OrderBy(h => h.FechaDesde)
                    .AsNoTracking()
                    .ToListAsync())
                .GroupBy(h => h.SocioId)
                .ToDictionary(g => g.Key, g => g.ToList());

            var pagosMasivos = await context.PagoSocio
                .Where(p => socioIds.Contains(p.SocioId) && p.Estado == EstadoPago.Confirmado)
                .GroupBy(p => p.SocioId)
                .Select(g => new { SocioId = g.Key, Total = g.Sum(p => (decimal)p.Monto) })
                .AsNoTracking()
                .ToDictionaryAsync(x => x.SocioId, x => x.Total);

            TimeZoneInfo zonaArgentina = TimeZoneInfo.FindSystemTimeZoneById("Argentina Standard Time");
            DateTime hoy = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zonaArgentina);

            foreach (var socioId in socioIds)
            {
                decimal totalCuotas = 0;

                if (periodosActivosMasivo.TryGetValue(socioId, out var periodosActivos) &&
                    historialCuotasMasivo.TryGetValue(socioId, out var historialCuotas))
                {
                    foreach (var periodo in periodosActivos)
                    {
                        var inicioP = periodo.FechaDesde;
                        var finP = periodo.FechaHasta ?? hoy;

                        var cuotasAplicables = historialCuotas.Where(c =>
                            c.FechaDesde <= finP &&
                            (c.FechaHasta == null || c.FechaHasta >= inicioP));

                        foreach (var cuota in cuotasAplicables)
                        {
                            DateTime inicioDeuda = inicioP > cuota.FechaDesde ? inicioP : cuota.FechaDesde;
                            DateTime finDeuda = (cuota.FechaHasta == null || cuota.FechaHasta > finP) ? finP : cuota.FechaHasta.Value;

                            if (inicioDeuda < finDeuda)
                            {
                                var cantidad = CalcularCantidadCuotas(inicioDeuda, finDeuda, cuota.FrecuenciaDePago);
                                totalCuotas += cantidad * (decimal)cuota.Monto;
                            }
                        }
                    }
                }

                decimal totalPagos = pagosMasivos.GetValueOrDefault(socioId, 0m);
                saldos[socioId] = totalPagos - totalCuotas;
            }

            return saldos;
        }

        private static int CalcularCantidadCuotas(DateTime fechaInicio, DateTime fechaFin, FrecuenciaPago frecuencia)
        {
            if (fechaFin < fechaInicio)
            {
                return 0;
            }

            // Calcular la diferencia en meses
            int mesesDiferencia = ((fechaFin.Year - fechaInicio.Year) * 12) + fechaFin.Month - fechaInicio.Month;

            // Si estamos dentro del mismo mes, contar al menos 1 cuota
            if (mesesDiferencia == 0)
            {
                mesesDiferencia = 1;
            }

            // Calcular cantidad de cuotas según frecuencia
            return frecuencia switch
            {
                FrecuenciaPago.Mensual => mesesDiferencia,
                FrecuenciaPago.Trimestral => (int)Math.Ceiling(mesesDiferencia / 3.0),
                FrecuenciaPago.Semestral => (int)Math.Ceiling(mesesDiferencia / 6.0),
                FrecuenciaPago.Anual => (int)Math.Ceiling(mesesDiferencia / 12.0),
                _ => mesesDiferencia
            };
        }
    }
}
