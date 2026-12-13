using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using FireForce.Shared.DTOs.Nominatim;
using FireForce.Shared.Enums;
using FireForce.Shared.Enums.Discriminadores;
using FireForce.Shared.Enums.Salidas;

namespace FireForce.Shared.DTOs.Salidas
{
    /// <summary>Códigos de los problemas de Salidas.</summary>
    public static class CodigosDeSalidas
    {
        public const string NoEncontrada = "salidas.no-encontrada";
        public const string NumeroRepetido = "salidas.numero-repetido";
        public const string TipoNoSoportado = "salidas.tipo-no-soportado";
        public const string TipoCambiado = "salidas.tipo-cambiado";
        public const string BomberoInexistente = "salidas.bombero-inexistente";
        public const string MovilInexistente = "salidas.movil-inexistente";
        public const string FuerzaInexistente = "salidas.fuerza-inexistente";
        public const string SalidaCambiada = "salidas.salida-cambiada";
    }

    /// <summary>
    /// Lo que se carga de una salida, al darla de alta o al editarla. Lo comparten el formulario y
    /// el servicio. Es la parte común a todos los tipos de emergencia: cada tipo tiene su clase con
    /// sus datos específicos (por ejemplo, <see cref="DatosDeIncendioVivienda"/>).
    /// </summary>
    [JsonPolymorphic(TypeDiscriminatorPropertyName = "tipo")]
    [JsonDerivedType(typeof(DatosDeIncendio), "incendio")]
    [JsonDerivedType(typeof(DatosDeIncendioComercio), "incendio-comercio")]
    [JsonDerivedType(typeof(DatosDeIncendioEstablecimientoEducativo), "incendio-establecimiento-educativo")]
    [JsonDerivedType(typeof(DatosDeIncendioEstablecimientoPublico), "incendio-establecimiento-publico")]
    [JsonDerivedType(typeof(DatosDeIncendioForestal), "incendio-forestal")]
    [JsonDerivedType(typeof(DatosDeIncendioHospitalesYClinicas), "incendio-hospitales-y-clinicas")]
    [JsonDerivedType(typeof(DatosDeIncendioIndustria), "incendio-industria")]
    [JsonDerivedType(typeof(DatosDeIncendioVivienda), "incendio-vivienda")]
    [JsonDerivedType(typeof(DatosDeIncendioAeronaves), "incendio-aeronaves")]
    [JsonDerivedType(typeof(DatosDeIncendioOtro), "incendio-otro")]
    [JsonDerivedType(typeof(DatosDeMaterialPeligroso), "material-peligroso")]
    [JsonDerivedType(typeof(DatosDeAccidente), "accidente")]
    [JsonDerivedType(typeof(DatosDeFactorClimatico), "factor-climatico")]
    [JsonDerivedType(typeof(DatosDeRescatePersona), "rescate-persona")]
    [JsonDerivedType(typeof(DatosDeRescateAnimal), "rescate-animal")]
    [JsonDerivedType(typeof(DatosDeServicioEspecialRepresentacion), "servicio-representacion")]
    [JsonDerivedType(typeof(DatosDeServicioEspecialPrevencion), "servicio-prevencion")]
    [JsonDerivedType(typeof(DatosDeServicioEspecialCapacitacion), "servicio-capacitacion")]
    [JsonDerivedType(typeof(DatosDeServicioEspecialColocacionDriza), "servicio-colocacion-driza")]
    [JsonDerivedType(typeof(DatosDeServicioEspecialSuministroAgua), "servicio-suministro-agua")]
    [JsonDerivedType(typeof(DatosDeServicioEspecialFalsaAlarma), "servicio-falsa-alarma")]
    [JsonDerivedType(typeof(DatosDeServicioEspecialRetiradoDeObito), "servicio-retirado-de-obito")]
    [JsonDerivedType(typeof(DatosDeServicioEspecialColaboracionFuerzasSeguridad), "servicio-colaboracion-fuerzas")]
    public abstract class DatosDeSalida
    {
        /// <summary>El id de la salida que se edita; 0 en un alta. Lo usa la pantalla para saber si edita.</summary>
        public int SalidaId { get; set; }

        [Required]
        public TipoDeEmergencia TipoEmergencia { get; set; }

        /// <summary>Número de salida, único dentro de su año.</summary>
        [Required]
        public int NumeroParte { get; set; }

        [Required]
        public int AnioNumeroParte { get; set; }

        /// <summary>Fecha de salida del cuartel.</summary>
        [Required]
        public DateTime FechaSalida { get; set; }

        /// <summary>Fecha de llegada al cuartel: la de salida, o el día siguiente si la hora de llegada es anterior.</summary>
        [Required]
        public DateTime FechaLlegada => TimeLlegada < TimeSalida ? FechaSalida.AddDays(1) : FechaSalida;

        [Required]
        public TimeOnly TimeSalida { get; set; }

        [Required]
        public TimeOnly TimeLlegada { get; set; }

        [Required]
        public DateTime HoraSalida => FechaSalida.Date.Add(TimeSalida.ToTimeSpan());

        [Required]
        public DateTime HoraLLegada => FechaLlegada.Date.Add(TimeLlegada.ToTimeSpan());

        /// <summary>Guardia convocada, si la hubo. Solo la usa el formulario.</summary>
        [EnumDataType(typeof(Guardia))]
        public Guardia? GuardiaSelecionada { get; set; }

        [Required(ErrorMessage = "La descripción del incidente o motivo de la salida es obligatoria.")]
        [StringLength(255, ErrorMessage = "La descripción no puede superar los 255 caracteres.")]
        public string? Descripcion { get; set; }

        /// <summary>La dirección elegida en el buscador de direcciones. Solo la usa el formulario.</summary>
        [Required]
        public Direccion DireccionDTO { get; set; } = new Direccion();

        [Required(ErrorMessage = "La dirección es obligatoria.")]
        [StringLength(255, ErrorMessage = "La dirección no puede superar los 255 caracteres.")]
        public string? Direccion { get; set; }

        public double? Latitud { get; set; }

        public double? Longitud { get; set; }

        [StringLength(50)]
        public string? PisoNumero { get; set; }

        [StringLength(50)]
        public string? Depto { get; set; }

        public List<DepartamentoDeSalida> Departamentos { get; set; } = new();

        [Required(ErrorMessage = "Elegí el tipo de zona.")]
        [EnumDataType(typeof(TipoZona))]
        public TipoZona? TipoZona { get; set; }

        [StringLength(255, ErrorMessage = "El nombre no puede superar los 255 caracteres.")]
        public string? NombreSolicitante { get; set; }

        [StringLength(255, ErrorMessage = "El apellido no puede superar los 255 caracteres.")]
        public string? ApellidoSolicitante { get; set; }

        [Range(1000000, 99999999, ErrorMessage = "El número de documento debe estar entre 1.000.000 y 99.999.999 para documentos argentinos.")]
        public string? DniSolicitante { get; set; }

        [Phone(ErrorMessage = "El número de telefono no tiene un formato válido.")]
        public string? TelefonoSolicitante { get; set; }

        [EnumDataType(typeof(TipoReceptoria))]
        public TipoReceptoria TipoReceptoria { get; set; } = TipoReceptoria.Casero;

        [StringLength(255, ErrorMessage = "El nombre no puede superar los 255 caracteres.")]
        public string? NombreReceptor { get; set; }

        [StringLength(255, ErrorMessage = "El apellido no puede superar los 255 caracteres.")]
        public string? ApellidoReceptor { get; set; }

        public int? BomberoReceptor { get; set; }

        public List<FuerzaEnSalida> FuerzasIntervinientes { get; set; } = new();

        public List<DamnificadoEnSalida> Damnificados { get; set; } = new();

        public List<VehiculoDamnificadoEnSalida> VehiculosDamnificados { get; set; } = new();

        public List<AnimalEnSalida> AnimalesDamnificados { get; set; } = new();

        public string? CompaniaAseguradora { get; set; }

        public string? NumeroPoliza { get; set; }

        public DateTime? FechaVencimiento { get; set; }

        /// <summary>Los móviles que salieron, con su chofer.</summary>
        public List<MovilEnSalida> Moviles { get; set; } = new();

        /// <summary>Los bomberos que participaron.</summary>
        public List<BomberoEnSalida> CuerpoParticipante { get; set; } = new();

        /// <summary>Id de la ficha del bombero a cargo de la salida.</summary>
        [Range(1, int.MaxValue, ErrorMessage = "Elegí al encargado del servicio.")]
        public int BomberoEncargadoId { get; set; }

        /// <summary>Id de la ficha del bombero que llenó la planilla.</summary>
        [Range(1, int.MaxValue, ErrorMessage = "Elegí quién llenó la planilla.")]
        public int BomberoPlanillaId { get; set; }

        [Required]
        [EnumDataType(typeof(TipoServicioSalida))]
        public TipoServicioSalida? TipoServicio { get; set; } = TipoServicioSalida.AsistenciaAccidental;
    }
}
