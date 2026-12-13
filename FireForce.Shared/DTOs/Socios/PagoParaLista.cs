using FireForce.Shared.Enums.Discriminadores;
using FireForce.Shared.Enums.Socios;
using FireForce.Shared.Extensions;

namespace FireForce.Shared.DTOs.Socios
{
    /// <summary>Un pago de un socio, con lo que muestran la lista de Pagos y las aprobaciones.</summary>
    public sealed record PagoParaLista
    {
        public int Id { get; init; }
        public int SocioId { get; init; }
        public string NombreSocio { get; init; } = string.Empty;
        public int NumeroSocio { get; init; }
        public DateTime Fecha { get; init; }
        public DateTime? FechaConfirmadoORechazado { get; init; }
        public string? RazonRechazo { get; init; }
        public double Monto { get; init; }
        public TipoPagoSocio Tipo { get; init; }
        public EstadoPago Estado { get; init; }
        public string? NombreCobrador { get; init; }
        public string? Observaciones { get; init; }

        public string TipoParaMostrar => Tipo.GetDisplayName();
        public string EstadoParaMostrar => Estado.GetDisplayName();
    }

    /// <summary>Un cobrador, para elegirlo en un <c>Select</c>.</summary>
    /// <param name="Id">Identificador de la ficha de cobrador.</param>
    public sealed record CobradorParaSelector(int Id, string NombreYApellido);
}
