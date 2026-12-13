using System.ComponentModel.DataAnnotations;

namespace FireForce.Shared.DTOs.Brigadas
{
    /// <summary>Códigos de los problemas de Brigadas.</summary>
    public static class CodigosDeBrigadas
    {
        public const string NoEncontrada = "brigadas.no-encontrada";
        public const string NombreRepetido = "brigadas.nombre-repetido";
        public const string BomberoInexistente = "brigadas.bombero-inexistente";

        /// <summary>El bombero ya integra la brigada.</summary>
        public const string YaIntegra = "brigadas.ya-integra";

        /// <summary>El bombero es el encargado de la brigada y no se agrega como integrante.</summary>
        public const string EsElEncargado = "brigadas.es-el-encargado";

        /// <summary>El bombero que se quiere quitar no integra la brigada.</summary>
        public const string NoIntegra = "brigadas.no-integra";
    }

    /// <summary>
    /// Lo que se carga de una brigada, al darla de alta o al editarla. Lo comparten el formulario
    /// y el servicio.
    /// </summary>
    public sealed class DatosDeBrigada
    {
        [Required(ErrorMessage = "El nombre de la brigada es obligatorio.")]
        [StringLength(255, ErrorMessage = "El nombre no puede exceder los 255 caracteres.")]
        public string? Nombre { get; set; }

        /// <summary>Ficha del bombero encargado.</summary>
        [Required(ErrorMessage = "Elegí el encargado de la brigada.")]
        public int? EncargadoId { get; set; }
    }
}
