using System.ComponentModel.DataAnnotations;

namespace FireForce.Shared.Enums
{
    // Se guarda como texto en la base: los nombres no cambian, solo las etiquetas.
    public enum TipoEstadoMovil
    {
        [Display(Name = "Activo")]
        Activo,
        [Display(Name = "Inactivo")]
        Inactivo,
        [Display(Name = "En reparación")]
        Reparacion,
        [Display(Name = "En limpieza")]
        Limpieza
    }
}
