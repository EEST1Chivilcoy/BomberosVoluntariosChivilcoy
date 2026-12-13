using System.ComponentModel.DataAnnotations;

namespace FireForce.Shared.Enums.Socios
{
    public enum EstadoPago
    {
        [Display(Name = "Pendiente de confirmación")]
        PendienteAConfirmar = 1,

        [Display(Name = "Confirmado")]
        Confirmado = 2,

        [Display(Name = "Rechazado")]
        Rechazado = 3
    }
}
