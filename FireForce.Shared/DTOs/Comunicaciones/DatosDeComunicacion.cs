using System.ComponentModel.DataAnnotations;
using FireForce.Shared.Enums;

namespace FireForce.Shared.DTOs.Comunicaciones
{
    /// <summary>Códigos de los problemas de Comunicaciones.</summary>
    public static class CodigosDeComunicaciones
    {
        public const string NoEncontrada = "comunicaciones.no-encontrada";
        public const string NumeroRepetido = "comunicaciones.numero-repetido";
        public const string BomberoInexistente = "comunicaciones.bombero-inexistente";
        public const string MovilInexistente = "comunicaciones.movil-inexistente";
        public const string BomberoConOtroEquipo = "comunicaciones.bombero-con-otro-equipo";
        public const string MovilConOtroEquipo = "comunicaciones.movil-con-otro-equipo";
        public const string SinAsignar = "comunicaciones.sin-asignar";
    }

    /// <summary>A quién está asignado un equipo de comunicación.</summary>
    public enum AsignacionDeEquipo
    {
        [Display(Name = "Sin asignar")]
        Ninguna,

        [Display(Name = "Bombero")]
        Bombero,

        [Display(Name = "Móvil")]
        Movil,
    }

    /// <summary>
    /// Lo que se carga de un equipo de comunicación (un handie), al darlo de alta o al editarlo. Lo
    /// comparten el formulario, que valida con estas Data Annotations, y el servicio, que las
    /// vuelve a validar junto con las reglas entre campos de <see cref="Validate"/>.
    /// </summary>
    public sealed class DatosDeComunicacion : IValidatableObject
    {
        /// <summary>Número del equipo. No se repite.</summary>
        [Required(ErrorMessage = "El número de equipo es obligatorio.")]
        [StringLength(255, ErrorMessage = "El número de equipo no puede superar los 255 caracteres.")]
        public string? NroEquipo { get; set; }

        public string? Marca { get; set; }

        public string? Modelo { get; set; }

        public string? NroSerie { get; set; }

        [Required(ErrorMessage = "Elegí el estado.")]
        [EnumDataType(typeof(TipoEstadoHandie), ErrorMessage = "El estado elegido no existe.")]
        public TipoEstadoHandie? Estado { get; set; } = TipoEstadoHandie.Stock;

        /// <summary>
        /// A quién está asignado. La pantalla ofrece asignar un equipo activo, pero no es una
        /// regla: hay equipos en reparación que siguen asignados (pregunta para el PO).
        /// </summary>
        [EnumDataType(typeof(AsignacionDeEquipo), ErrorMessage = "La asignación elegida no existe.")]
        public AsignacionDeEquipo Asignacion { get; set; } = AsignacionDeEquipo.Ninguna;

        /// <summary>Ficha del bombero, cuando <see cref="Asignacion"/> es <see cref="AsignacionDeEquipo.Bombero"/>.</summary>
        public int? BomberoId { get; set; }

        /// <summary>Id del móvil, cuando <see cref="Asignacion"/> es <see cref="AsignacionDeEquipo.Movil"/>.</summary>
        public int? MovilId { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Asignacion == AsignacionDeEquipo.Bombero && BomberoId is null)
                yield return new ValidationResult("Elegí el bombero.", new[] { nameof(BomberoId) });

            if (Asignacion == AsignacionDeEquipo.Movil && MovilId is null)
                yield return new ValidationResult("Elegí el móvil.", new[] { nameof(MovilId) });
        }
    }
}
