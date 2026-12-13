using System.ComponentModel.DataAnnotations;

namespace FireForce.Shared.DTOs.Fuerzas
{
    /// <summary>Códigos de los problemas de Fuerzas intervinientes.</summary>
    public static class CodigosDeFuerzas
    {
        public const string NoEncontrada = "fuerzas.no-encontrada";
        public const string NombreRepetido = "fuerzas.nombre-repetido";

        /// <summary>La fuerza figura en al menos una salida y no se puede borrar.</summary>
        public const string EnUso = "fuerzas.en-uso";
    }

    /// <summary>
    /// Lo que se carga de una fuerza interviniente (policía, defensa civil, una empresa de
    /// servicios), al darla de alta o al editarla. Lo comparten el formulario y el servicio.
    /// </summary>
    public sealed class DatosDeFuerza
    {
        [Required(ErrorMessage = "El nombre de la fuerza es obligatorio.")]
        [StringLength(255, ErrorMessage = "El nombre no puede superar los 255 caracteres.")]
        public string? Nombre { get; set; }
    }
}
