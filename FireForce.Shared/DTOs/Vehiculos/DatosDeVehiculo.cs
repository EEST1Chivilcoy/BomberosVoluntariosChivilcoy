using System.ComponentModel.DataAnnotations;
using FireForce.Shared.Enums;

namespace FireForce.Shared.DTOs.Vehiculos
{
    /// <summary>Códigos de los problemas de Vehículos.</summary>
    public static class CodigosDeVehiculos
    {
        public const string NoEncontrado = "vehiculos.no-encontrado";
        public const string NumeroRepetido = "vehiculos.numero-repetido";
        public const string EncargadoInexistente = "vehiculos.encargado-inexistente";
        public const string SinFoto = "vehiculos.sin-foto";
        public const string TipoEnUso = "vehiculos.tipo-en-uso";
    }

    /// <summary>
    /// Lo que se carga de una unidad (un móvil o una embarcación), al darla de alta o al editarla.
    /// Lo comparten el formulario, que valida con estas Data Annotations, y el servicio, que las
    /// vuelve a validar. Los datos de la ficha técnica de un móvil se ignoran en una embarcación.
    /// </summary>
    public sealed class DatosDeVehiculo
    {
        public bool EsEmbarcacion { get; set; }

        [Required(ErrorMessage = "El número de la unidad es obligatorio.")]
        [StringLength(255, ErrorMessage = "El número de la unidad no puede superar los 255 caracteres.")]
        public string? NumeroMovil { get; set; }

        [Required(ErrorMessage = "Elegí el estado de la unidad.")]
        [EnumDataType(typeof(TipoEstadoMovil), ErrorMessage = "El estado elegido no existe.")]
        public TipoEstadoMovil? Estado { get; set; } = TipoEstadoMovil.Activo;

        /// <summary>Ficha del bombero encargado; la unidad puede no tenerlo.</summary>
        public int? EncargadoId { get; set; }

        [StringLength(255, ErrorMessage = "El tipo no puede superar los 255 caracteres.")]
        public string? Tipo { get; set; }

        [StringLength(255, ErrorMessage = "La marca no puede superar los 255 caracteres.")]
        public string? Marca { get; set; }

        [StringLength(255, ErrorMessage = "El modelo no puede superar los 255 caracteres.")]
        public string? Modelo { get; set; }

        [Range(1900, 2100, ErrorMessage = "El año debe estar entre 1900 y 2100.")]
        public int? Año { get; set; }

        [StringLength(255, ErrorMessage = "La patente no puede superar los 255 caracteres.")]
        public string? Patente { get; set; }

        [StringLength(255, ErrorMessage = "El combustible no puede superar los 255 caracteres.")]
        public string? Combustible { get; set; }

        public DateTime? FechaUltimoService { get; set; }

        public DateTime? FechaProximoService { get; set; }

        public string? Observaciones { get; set; }

        // --- Ficha técnica de un móvil ---

        [StringLength(255, ErrorMessage = "El número de motor no puede superar los 255 caracteres.")]
        public string? NumeroMotor { get; set; }

        [StringLength(255, ErrorMessage = "El número de chasis no puede superar los 255 caracteres.")]
        public string? NumeroChasis { get; set; }

        [StringLength(255, ErrorMessage = "El modelo de bomba no puede superar los 255 caracteres.")]
        public string? ModeloBomba { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Los litros de combustible no pueden ser negativos.")]
        public int? CantidadLitros { get; set; }

        [StringLength(255, ErrorMessage = "El tipo de aceite no puede superar los 255 caracteres.")]
        public string? TipoAceite { get; set; }

        [StringLength(255, ErrorMessage = "La marca de aceite no puede superar los 255 caracteres.")]
        public string? MarcaAceite { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Los litros de aceite no pueden ser negativos.")]
        public int? CantidadAceite { get; set; }

        [StringLength(255, ErrorMessage = "El modelo de filtro de aire no puede superar los 255 caracteres.")]
        public string? ModeloFiltroAire { get; set; }

        [StringLength(255, ErrorMessage = "Las medidas de las cubiertas no pueden superar los 255 caracteres.")]
        public string? MedidasCubiertas { get; set; }

        [StringLength(255, ErrorMessage = "La presión de las cubiertas no puede superar los 255 caracteres.")]
        public string? LibrasCubiertas { get; set; }

        [EnumDataType(typeof(TipoCajaVelocidades), ErrorMessage = "El tipo de caja elegido no existe.")]
        public TipoCajaVelocidades? CajaVelocidades { get; set; }

        [EnumDataType(typeof(TipoTension), ErrorMessage = "El tipo de tensión elegido no existe.")]
        public TipoTension? TensionCElectrico { get; set; }

        [EnumDataType(typeof(TipoDireccionUnidades), ErrorMessage = "El tipo de dirección elegido no existe.")]
        public TipoDireccionUnidades? TipoDireccion { get; set; }

        [StringLength(255, ErrorMessage = "La marca de batería no puede superar los 255 caracteres.")]
        public string? MarcaBateria { get; set; }

        public DateTime? FechaUltCambioBateria { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "El kilometraje no puede ser negativo.")]
        public int? Kilometraje { get; set; }

        /// <summary>
        /// Una copia lista para validar y guardar: en una embarcación, sin la ficha técnica del
        /// móvil, que el formulario oculta y no se guarda, así un valor viejo ahí no frena el guardado.
        /// </summary>
        public DatosDeVehiculo ParaGuardar()
        {
            var copia = (DatosDeVehiculo)MemberwiseClone();
            if (!EsEmbarcacion)
                return copia;

            copia.NumeroMotor = copia.NumeroChasis = copia.ModeloBomba = null;
            copia.TipoAceite = copia.MarcaAceite = copia.ModeloFiltroAire = null;
            copia.MedidasCubiertas = copia.LibrasCubiertas = copia.MarcaBateria = null;
            copia.CantidadLitros = copia.CantidadAceite = copia.Kilometraje = null;
            copia.CajaVelocidades = null;
            copia.TensionCElectrico = null;
            copia.TipoDireccion = null;
            copia.FechaUltCambioBateria = null;
            return copia;
        }
    }

    /// <summary>
    /// Una foto nueva para la unidad. Al editar, <c>null</c> conserva la que tiene.
    /// </summary>
    public sealed class FotoDeVehiculo : IValidatableObject
    {
        /// <summary>Tamaño máximo de la foto: 5 MB.</summary>
        public const int TamanoMaximo = 5 * 1024 * 1024;

        [Required(ErrorMessage = "La foto no tiene nombre.")]
        [StringLength(255, ErrorMessage = "El nombre de la foto no puede superar los 255 caracteres.")]
        public string? Nombre { get; set; }

        /// <summary>Tipo MIME: solo <c>image/jpeg</c> o <c>image/png</c>.</summary>
        [Required(ErrorMessage = "La foto no tiene tipo.")]
        [RegularExpression("^image/(jpeg|png)$", ErrorMessage = "La foto tiene que ser JPG o PNG.")]
        public string? Tipo { get; set; }

        [Required(ErrorMessage = "La foto está vacía.")]
        public string? Base64 { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (string.IsNullOrEmpty(Base64))
                yield break;

            var bytes = new byte[Base64.Length * 3 / 4 + 3];
            if (!Convert.TryFromBase64String(Base64, bytes, out var largo) || largo == 0)
                yield return new ValidationResult("No se pudo leer la foto.", new[] { nameof(Base64) });
            else if (largo > TamanoMaximo)
                yield return new ValidationResult("La foto no puede superar los 5 MB.", new[] { nameof(Base64) });
        }
    }
}
