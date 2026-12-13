using System.ComponentModel.DataAnnotations;
using FireForce.Shared.Enums.Discriminadores;

namespace FireForce.Shared.DTOs.PartesVehiculo
{
    /// <summary>Códigos de los problemas de Partes de vehículo.</summary>
    public static class CodigosDePartesVehiculo
    {
        public const string NoEncontrada = "partes-vehiculo.no-encontrada";
        public const string NombreRepetido = "partes-vehiculo.nombre-repetido";
    }

    /// <summary>
    /// Lo que se carga de una parte de vehículo, al darla de alta o al editarla. Lo comparten el
    /// formulario, que valida con estas Data Annotations, y el servicio, que las vuelve a validar.
    /// </summary>
    public sealed class DatosDeParteVehiculo
    {
        [Required(ErrorMessage = "El nombre de la parte es obligatorio.")]
        [StringLength(100, ErrorMessage = "El nombre no puede exceder los 100 caracteres.")]
        public string? Nombre { get; set; }

        [Required(ErrorMessage = "Debe seleccionar la categoría de la parte del vehículo.")]
        [EnumDataType(typeof(CategoriaParteVehiculo), ErrorMessage = "La categoría elegida no existe.")]
        public CategoriaParteVehiculo? Categoria { get; set; }
    }
}
