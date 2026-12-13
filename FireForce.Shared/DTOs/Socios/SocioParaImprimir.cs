using FireForce.Shared.Enums.Discriminadores;
using FireForce.Shared.Enums.Socios;

namespace FireForce.Shared.DTOs.Socios
{
    /// <summary>
    /// Un socio con los datos que usan los listados impresos (lista de socios, lista de cobranza
    /// anual y bonos). El formato de cada documento lo arma su página.
    /// </summary>
    public sealed record SocioParaImprimir
    {
        public int NroSocio { get; init; }
        public TipoSocio? Tipo { get; init; }
        public string? Nombre { get; init; }
        public string? Apellido { get; init; }
        public string? DocumentoOCUIT { get; init; }
        public string? Direccion { get; init; }
        public string? DireccionSecundaria { get; init; }
        public string? NotaAdicional { get; init; }
        public string? Telefono { get; init; }
        public Zona? Zona { get; init; }
        public FrecuenciaPago? FrecuenciaDePago { get; init; }
        public double MontoCuota { get; init; }
        public TipoEstadoSocio? EstadoSocio { get; init; }

        /// <summary>
        /// Los meses del año (1 a 12) en los que al socio le corresponde pagar la cuota, según su
        /// frecuencia de pago.
        /// </summary>
        public IReadOnlyList<int> MesesDeCobro { get; init; } = Array.Empty<int>();
    }
}
