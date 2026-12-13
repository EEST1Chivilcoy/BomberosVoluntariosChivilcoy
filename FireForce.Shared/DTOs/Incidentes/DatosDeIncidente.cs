using System.ComponentModel.DataAnnotations;
using FireForce.Shared.Enums.Discriminadores;
using FireForce.Shared.Enums.Firmas;

namespace FireForce.Shared.DTOs.Incidentes
{
    /// <summary>
    /// Lo que se carga al registrar un incidente. Quién lo reporta no va acá: es quien tiene la
    /// sesión iniciada, y el encargado sale del móvil o de la dependencia afectada.
    /// </summary>
    public sealed class DatosDeIncidente : IValidatableObject
    {
        [EnumDataType(typeof(TipoDeIncidente), ErrorMessage = "Elegí si el incidente es de un móvil o de una dependencia.")]
        public TipoDeIncidente Tipo { get; set; } = TipoDeIncidente.Movil;

        [EnumDataType(typeof(CategoriaIncidente), ErrorMessage = "La categoría elegida no existe.")]
        public CategoriaIncidente Categoria { get; set; } = CategoriaIncidente.Novedad;

        [Required(ErrorMessage = "La descripción es obligatoria.")]
        [StringLength(1000, MinimumLength = 5, ErrorMessage = "La descripción debe tener entre 5 y 1000 caracteres.")]
        public string? Descripcion { get; set; }

        /// <summary>El móvil o la embarcación afectada, si <see cref="Tipo"/> es móvil.</summary>
        public int? VehiculoId { get; set; }

        /// <summary>La dependencia afectada, si <see cref="Tipo"/> es dependencia.</summary>
        public int? DependenciaId { get; set; }

        /// <summary>
        /// El objeto afectado depende del tipo. El <c>Form</c> de Ant Design no ejecuta esta
        /// validación: la hace el servicio, y la pantalla marca el campo con
        /// <c>ErroresDelServicio</c>.
        /// </summary>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Tipo == TipoDeIncidente.Movil && VehiculoId is null or <= 0)
                yield return new ValidationResult("Seleccioná el móvil afectado.", new[] { nameof(VehiculoId) });

            if (Tipo == TipoDeIncidente.Dependencia && DependenciaId is null or <= 0)
                yield return new ValidationResult("Seleccioná la dependencia afectada.", new[] { nameof(DependenciaId) });

            // El largo mínimo cuenta sin los espacios de los extremos, que no se guardan.
            if (Descripcion is not null && Descripcion.Trim().Length < 5)
                yield return new ValidationResult("La descripción debe tener entre 5 y 1000 caracteres.", new[] { nameof(Descripcion) });
        }
    }

    /// <summary>Lo que se carga al aprobar o rechazar un incidente.</summary>
    public sealed class DatosDeResolucion
    {
        /// <summary>Firmas que se otorgan al solicitante. Al rechazar no se usa.</summary>
        [Range(0, 100, ErrorMessage = "La cantidad de firmas debe estar entre 0 y 100.")]
        public int CantidadFirmas { get; set; }

        [StringLength(500, ErrorMessage = "Las observaciones no pueden superar los 500 caracteres.")]
        public string? Observaciones { get; set; }
    }

    /// <summary>Lo que se carga al derivar un incidente o una tarea a otra dependencia.</summary>
    public sealed class DatosDeDerivacion : IValidatableObject
    {
        [Required(ErrorMessage = "Seleccioná el departamento destino.")]
        [Range(1, int.MaxValue, ErrorMessage = "Seleccioná el departamento destino.")]
        public int? DependenciaDestinoId { get; set; }

        [Required(ErrorMessage = "El nombre de la tarea es obligatorio.")]
        [StringLength(150, MinimumLength = 3, ErrorMessage = "El nombre debe tener entre 3 y 150 caracteres.")]
        public string? Nombre { get; set; }

        [Required(ErrorMessage = "La descripción de la tarea es obligatoria.")]
        [StringLength(1000, MinimumLength = 5, ErrorMessage = "La descripción debe tener entre 5 y 1000 caracteres.")]
        public string? Descripcion { get; set; }

        /// <summary>La tarea que se deriva, en una cadena de derivaciones; <c>null</c> si se deriva el incidente.</summary>
        public int? TareaPadreId { get; set; }

        /// <summary>El largo mínimo cuenta sin los espacios de los extremos, que no se guardan.</summary>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Nombre is not null && Nombre.Trim().Length < 3)
                yield return new ValidationResult("El nombre debe tener entre 3 y 150 caracteres.", new[] { nameof(Nombre) });

            if (Descripcion is not null && Descripcion.Trim().Length < 5)
                yield return new ValidationResult("La descripción debe tener entre 5 y 1000 caracteres.", new[] { nameof(Descripcion) });
        }
    }

    /// <summary>Lo que se carga al cambiar el estado de una tarea.</summary>
    public sealed class DatosDeCambioDeEstado
    {
        [EnumDataType(typeof(EstadoTarea), ErrorMessage = "El estado elegido no existe.")]
        public EstadoTarea Estado { get; set; }

        [StringLength(500, ErrorMessage = "La descripción no puede superar los 500 caracteres.")]
        public string? Observaciones { get; set; }
    }
}
