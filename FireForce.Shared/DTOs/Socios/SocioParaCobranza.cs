using FireForce.Shared.Enums.Socios;

namespace FireForce.Shared.DTOs.Socios
{
    /// <summary>
    /// Un socio que paga en efectivo, con lo que necesita quien cobra: dónde encontrarlo y su saldo.
    /// </summary>
    public sealed record SocioParaCobranza
    {
        public int SocioId { get; init; }
        public int NumeroSocio { get; init; }
        public string NombreApellidoONombreEmpresa { get; init; } = string.Empty;
        public string DocumentoORazonSocial { get; init; } = string.Empty;
        public string Domicilio { get; init; } = string.Empty;
        public string? DomicilioSecundario { get; init; }

        /// <summary>
        /// Pagos confirmados menos cuotas adeudadas: negativo es deuda, positivo es saldo a favor.
        /// El cálculo es el de siempre y está pendiente de revisión (sección 6 del plan).
        /// </summary>
        public decimal Saldo { get; init; }

        public decimal? Latitud { get; init; }
        public decimal? Longitud { get; init; }
        public decimal? LatitudSecundaria { get; init; }
        public decimal? LongitudSecundaria { get; init; }
        public string? NotaAdicional { get; init; }
        public string? Telefono { get; init; }
        public decimal MontoCuota { get; init; }
        public Zona? Zona { get; init; }
    }
}
