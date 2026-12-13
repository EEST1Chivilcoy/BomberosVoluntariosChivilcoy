using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using FireForce.Shared.Enums.Socios;

namespace FireForce.Shared.DTOs.Socios
{
    /// <summary>Códigos de los problemas y las advertencias de Socios y sus pagos.</summary>
    public static class CodigosDeSocios
    {
        public const string NoEncontrado = "socios.no-encontrado";
        public const string NumeroRepetido = "socios.numero-repetido";
        public const string DocumentoRepetido = "socios.documento-repetido";

        /// <summary>Advertencia: el número elegido ya estaba tomado y el alta usó el siguiente libre.</summary>
        public const string NumeroReasignado = "socios.numero-reasignado";

        public const string PagoNoEncontrado = "pagos.no-encontrado";
        public const string CobradorInexistente = "pagos.cobrador-inexistente";

        /// <summary>Quien registra el pago en Cobranza no tiene una ficha de cobrador.</summary>
        public const string SinFichaDeCobrador = "pagos.sin-ficha-de-cobrador";

        /// <summary>El pago ya no está pendiente: otra persona lo confirmó o lo rechazó.</summary>
        public const string PagoYaResuelto = "pagos.ya-resuelto";

        /// <summary>No se sabe quién usa el sistema, y un pago se resuelve siempre con su autor.</summary>
        public const string SinUsuario = "pagos.sin-usuario";
    }

    /// <summary>
    /// Lo que se carga de un socio, al darlo de alta o al editarlo. Lo comparten el formulario y el
    /// servicio. Es la parte común: cada tipo de socio tiene su clase, con sus propios datos y
    /// formatos (<see cref="DatosDeSocioPersona"/>, <see cref="DatosDeSocioEmpresa"/>), así el
    /// formulario marca el formato del documento o del CUIT.
    /// </summary>
    [JsonPolymorphic(TypeDiscriminatorPropertyName = "tipo")]
    [JsonDerivedType(typeof(DatosDeSocioPersona), "persona")]
    [JsonDerivedType(typeof(DatosDeSocioEmpresa), "empresa")]
    public abstract class DatosDeSocio
    {
        [Required(ErrorMessage = "El número de socio es obligatorio.")]
        public int? NroSocio { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(255, ErrorMessage = "El nombre no puede superar los 255 caracteres.")]
        public string? Nombre { get; set; }

        public string? Direccion { get; set; }

        public double? Latitud { get; set; }

        public double? Longitud { get; set; }

        public string? DireccionSecundaria { get; set; }

        public double? LatitudSecundaria { get; set; }

        public double? LongitudSecundaria { get; set; }

        [Required(ErrorMessage = "La zona es obligatoria.")]
        [EnumDataType(typeof(Zona), ErrorMessage = "La zona elegida no existe.")]
        public Zona? Zona { get; set; }

        public DateTime? FechaIngreso { get; set; }

        [StringLength(255, ErrorMessage = "La ocupación no puede superar los 255 caracteres.")]
        public string? Ocupacion { get; set; }

        public string? NotaAdicional { get; set; }

        [Required(ErrorMessage = "El estado es obligatorio.")]
        [EnumDataType(typeof(TipoEstadoSocio), ErrorMessage = "El estado elegido no existe.")]
        public TipoEstadoSocio? EstadoSocio { get; set; } = TipoEstadoSocio.Activo;

        [StringLength(255, ErrorMessage = "El teléfono no puede superar los 255 caracteres.")]
        [Phone(ErrorMessage = "El número de telefono no tiene un formato válido.")]
        public string? Telefono { get; set; }

        [StringLength(255, ErrorMessage = "El email no puede superar los 255 caracteres.")]
        [EmailAddress(ErrorMessage = "El email no tiene un formato válido.")]
        public string? Email { get; set; }

        [Required(ErrorMessage = "El valor de la cuota es obligatoria.")]
        public double? CuotaValor { get; set; }

        [Required(ErrorMessage = "La frecuencia de pago es obligatoria.")]
        [EnumDataType(typeof(FrecuenciaPago), ErrorMessage = "La frecuencia elegida no existe.")]
        public FrecuenciaPago? FrecuenciaPago { get; set; }

        [Required(ErrorMessage = "La forma de pago es obligatoria.")]
        [EnumDataType(typeof(FormaDePago), ErrorMessage = "La forma de pago elegida no existe.")]
        public FormaDePago? FormaPago { get; set; }
    }

    /// <summary>Un socio que es una persona.</summary>
    public sealed class DatosDeSocioPersona : DatosDeSocio
    {
        [StringLength(8, MinimumLength = 7, ErrorMessage = "El documento debe tener entre 7 y 8 dígitos.")]
        [RegularExpression(@"^\d{7,8}$", ErrorMessage = "El documento debe contener solo números.")]
        public string? Documento { get; set; }

        [Required(ErrorMessage = "El apellido es obligatorio.")]
        [StringLength(255, ErrorMessage = "El apellido no puede superar los 255 caracteres.")]
        public string? Apellido { get; set; }

        public DateTime? FechaNacimiento { get; set; }
    }

    /// <summary>Un socio que es una empresa.</summary>
    public sealed class DatosDeSocioEmpresa : DatosDeSocio
    {
        [StringLength(11, MinimumLength = 11, ErrorMessage = "El CUIT debe tener exactamente 11 dígitos.")]
        [RegularExpression(@"^(20|23|24|27|30|33|34)\d{8}\d$", ErrorMessage = "El CUIT no tiene un formato válido.")]
        public string? CUIT { get; set; }
    }
}
