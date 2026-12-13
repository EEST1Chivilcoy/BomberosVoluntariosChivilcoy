using System.ComponentModel.DataAnnotations;
namespace FireForce.Shared.Enums
{
    public enum TipoEstadoHandie
    {
        // Se guarda como texto en la base: el nombre no cambia, solo la etiqueta.
        [Display(Name = "Stock")]
        Stock,
        [Display(Name = "Activo")]
        Activo,
        [Display(Name = "Baja")]
        Baja,
        [Display(Name = "Reparación")]
        Reparacion
    }
}
