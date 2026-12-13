using System.ComponentModel.DataAnnotations;

namespace FireForce.Shared.Enums
{
    /// <summary>
    /// Estado de una licencia. Se guarda como texto (el nombre del valor): no renombrar los valores
    /// sin una migración de datos.
    /// </summary>
    public enum TipoEstadoLicencia
    {
        [Display(Name = "Aprobada")]
        Aprobada,

        [Display(Name = "Pendiente")]
        Pendiente,

        [Display(Name = "Rechazada")]
        Rechazada
    }
}
