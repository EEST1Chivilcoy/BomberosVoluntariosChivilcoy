using FireForce.Shared.Enums.Socios;

namespace FireForce.Core.Services.Socios
{
    /// <summary>
    /// En qué meses le corresponde pagar la cuota a un socio, según su frecuencia de pago. Lo usan
    /// los bonos (a quién se le emite bono en un mes) y la lista de cobranza anual (qué casillas
    /// lleva cada socio). Antes estaba repetido en las dos páginas.
    /// </summary>
    internal static class CalendarioDeCuotas
    {
        public static bool CorrespondeAlMes(FrecuenciaPago? frecuenciaPago, int mes)
        {
            return frecuenciaPago switch
            {
                FrecuenciaPago.Mensual => true,
                FrecuenciaPago.Trimestral => mes is 1 or 4 or 7 or 10,
                FrecuenciaPago.Semestral => mes is 1 or 7,
                FrecuenciaPago.Anual => mes == 1,
                _ => false
            };
        }

        public static IReadOnlyList<int> MesesDeCobro(FrecuenciaPago? frecuenciaPago) =>
            Enumerable.Range(1, 12).Where(mes => CorrespondeAlMes(frecuenciaPago, mes)).ToArray();
    }
}
