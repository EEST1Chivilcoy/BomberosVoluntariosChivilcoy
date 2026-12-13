using System.ComponentModel.DataAnnotations;

namespace FireForce.Shared.DTOs.Dependencias
{
    /// <summary>Códigos de los problemas de Dependencias.</summary>
    public static class CodigosDeDependencias
    {
        public const string NoEncontrada = "dependencias.no-encontrada";
        public const string EncargadoInexistente = "dependencias.encargado-inexistente";
        public const string BomberoInexistente = "dependencias.bombero-inexistente";
        public const string EnUso = "dependencias.en-uso";
        public const string YaEsIntegrante = "dependencias.ya-es-integrante";
        public const string EncargadoComoIntegrante = "dependencias.encargado-como-integrante";
        public const string NoEsIntegrante = "dependencias.no-es-integrante";
    }

    /// <summary>
    /// Lo que se carga de una dependencia, al darla de alta o al editarla. Lo comparten el
    /// formulario, que valida con estas Data Annotations, y el servicio, que las vuelve a validar.
    /// </summary>
    public sealed class DatosDeDependencia
    {
        [Required(ErrorMessage = "El nombre de la dependencia es obligatorio.")]
        [StringLength(255, ErrorMessage = "El nombre no puede superar los 255 caracteres.")]
        public string? Nombre { get; set; }

        /// <summary>Ficha del bombero encargado de la dependencia.</summary>
        [Required(ErrorMessage = "Elegí el encargado.")]
        public int? EncargadoId { get; set; }
    }
}
