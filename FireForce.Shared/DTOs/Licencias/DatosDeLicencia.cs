using System.ComponentModel.DataAnnotations;
using FireForce.Shared.Enums;

namespace FireForce.Shared.DTOs.Licencias
{
    /// <summary>Códigos de los problemas de Licencias.</summary>
    public static class CodigosDeLicencias
    {
        public const string BomberoInexistente = "licencias.bombero-inexistente";

        public const string InicioPasado = "licencias.inicio-pasado";

        public const string NoEncontrada = "licencias.no-encontrada";

        /// <summary>
        /// La licencia ya no está pendiente: otra persona la aprobó o la rechazó, o venció sin
        /// aprobarse. La pantalla recarga la lista.
        /// </summary>
        public const string YaResuelta = "licencias.ya-resuelta";
    }

    /// <summary>
    /// Datos de una licencia nueva. Lo usan el formulario de la pantalla y el servicio, así las
    /// reglas de formato se escriben una sola vez.
    /// </summary>
    public class DatosDeLicencia : IValidatableObject
    {
        /// <summary>Largo máximo de la descripción, el mismo que ya permitía el formulario.</summary>
        public const int LargoMaximoDescripcion = 500;

        /// <summary>Ficha del bombero que pide la licencia.</summary>
        [Required(ErrorMessage = "Elegí el bombero.")]
        public int? BomberoId { get; set; }

        [Required(ErrorMessage = "Elegí el tipo de licencia.")]
        [EnumDataType(typeof(TipoLicencia), ErrorMessage = "El tipo de licencia no existe.")]
        public TipoLicencia? Tipo { get; set; }

        /// <summary>Primer día de la licencia. No puede ser anterior a hoy: lo controla el servicio.</summary>
        [Required(ErrorMessage = "Ingresá la fecha de inicio.")]
        public DateOnly? Desde { get; set; } = DateOnly.FromDateTime(DateTime.Today);

        /// <summary>Último día de la licencia.</summary>
        [Required(ErrorMessage = "Ingresá la fecha de finalización.")]
        public DateOnly? Hasta { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

        [MaxLength(LargoMaximoDescripcion, ErrorMessage = "La descripción admite hasta 500 caracteres.")]
        public string? Descripcion { get; set; }

        /// <summary>Días de la licencia, contando el primero y el último; <c>null</c> sin las dos fechas.</summary>
        public int? Dias => Desde is { } desde && Hasta is { } hasta && hasta >= desde
            ? hasta.DayNumber - desde.DayNumber + 1
            : null;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Desde is not null && Hasta is not null && Hasta < Desde)
                yield return new ValidationResult("La fecha de finalización no puede ser anterior a la de inicio.", new[] { nameof(Hasta) });
        }
    }

    /// <summary>Motivo por el que se rechaza una licencia pendiente.</summary>
    public class DatosDeRechazoDeLicencia
    {
        [Required(ErrorMessage = "Ingresá el motivo del rechazo.")]
        [MaxLength(DatosDeLicencia.LargoMaximoDescripcion, ErrorMessage = "El motivo admite hasta 500 caracteres.")]
        public string? Motivo { get; set; }
    }
}
