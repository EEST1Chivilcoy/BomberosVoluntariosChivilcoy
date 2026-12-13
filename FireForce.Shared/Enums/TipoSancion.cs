using System.ComponentModel.DataAnnotations;
namespace FireForce.Shared.Enums
{
    public enum TipoSancion
    {
        [Display(Name = "Sanción")]
        Sancion,
        // El nombre se guarda como texto en la base: corregir su ortografía necesita una migración de datos.
        [Display(Name = "Apercibimiento")]
        Apercebimiento,
        [Display(Name = "Baja")]
        Baja
    }
}
