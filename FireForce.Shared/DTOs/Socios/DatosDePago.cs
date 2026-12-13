using System.ComponentModel.DataAnnotations;

namespace FireForce.Shared.DTOs.Socios
{
    /// <summary>
    /// Un pago en efectivo que carga secretaría o administración desde Pagos: elige el socio y el
    /// cobrador que lo recibió. Queda pendiente de confirmación.
    /// </summary>
    public sealed class DatosDePago
    {
        [Required(ErrorMessage = "Elegí el socio.")]
        public int? SocioId { get; set; }

        [Required(ErrorMessage = "Elegí el cobrador.")]
        public int? CobradorId { get; set; }

        [Required(ErrorMessage = "El monto es obligatorio.")]
        [Range(0.01, double.MaxValue, ErrorMessage = "El monto tiene que ser mayor que cero.")]
        public double? Monto { get; set; }

        [Required(ErrorMessage = "La fecha es obligatoria.")]
        public DateTime? Fecha { get; set; } = DateTime.Today;

        public string? Observaciones { get; set; }
    }

    /// <summary>
    /// Un pago en efectivo que registra un cobrador desde Cobranza. El cobrador no viaja: es quien
    /// tiene la sesión iniciada. Queda pendiente de confirmación.
    /// </summary>
    public sealed class DatosDePagoDeCobranza
    {
        [Required(ErrorMessage = "Falta el socio.")]
        public int? SocioId { get; set; }

        [Required(ErrorMessage = "El monto es obligatorio.")]
        [Range(0.01, double.MaxValue, ErrorMessage = "Por favor, ingrese un monto válido.")]
        public double? Monto { get; set; }

        [Required(ErrorMessage = "La fecha es obligatoria.")]
        public DateTime? Fecha { get; set; } = DateTime.Now;

        public string? Observaciones { get; set; }
    }

    /// <summary>El motivo con el que se rechaza un pago pendiente.</summary>
    public sealed class DatosDeRechazo
    {
        [Required(ErrorMessage = "Debe ingresar un motivo para rechazar el pago.")]
        public string? Razon { get; set; }
    }
}
