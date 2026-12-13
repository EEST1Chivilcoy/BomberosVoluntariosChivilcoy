using System.ComponentModel.DataAnnotations;
using FireForce.Shared.Enums;

namespace FireForce.Shared.DTOs.Sanciones
{
    /// <summary>
    /// Datos de una sanción nueva. Lo usan el formulario de la pantalla y el servicio, así las
    /// reglas de formato se escriben una sola vez.
    /// </summary>
    public class NuevaSancion : IValidatableObject
    {
        /// <summary>Ficha del bombero sancionado.</summary>
        [Required(ErrorMessage = "Elegí el bombero.")]
        public int? BomberoId { get; set; }

        [Required(ErrorMessage = "Elegí el tipo de sanción.")]
        [EnumDataType(typeof(TipoSancion), ErrorMessage = "El tipo de sanción no existe.")]
        public TipoSancion? Tipo { get; set; } = TipoSancion.Sancion;

        [Required(ErrorMessage = "Elegí el área que sanciona.")]
        [EnumDataType(typeof(AreaSancion), ErrorMessage = "El área no existe.")]
        public AreaSancion? Area { get; set; }

        [Required(ErrorMessage = "Ingresá la fecha.")]
        public DateOnly? FechaDesde { get; set; } = DateOnly.FromDateTime(DateTime.Today);

        /// <summary>
        /// Último día de la sanción. Solo lo tiene el tipo <see cref="TipoSancion.Sancion"/>: los
        /// demás tipos son de un día y el servicio lo ignora.
        /// </summary>
        public DateOnly? FechaHasta { get; set; } = DateOnly.FromDateTime(DateTime.Today);

        public string? Descripcion { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Tipo != TipoSancion.Sancion)
                yield break;

            if (FechaHasta is null)
                yield return new ValidationResult("Ingresá la fecha hasta.", new[] { nameof(FechaHasta) });
            else if (FechaDesde is not null && FechaHasta < FechaDesde)
                yield return new ValidationResult("La fecha hasta no puede ser anterior a la fecha desde.", new[] { nameof(FechaHasta) });
        }
    }
}
