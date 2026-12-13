using System.ComponentModel.DataAnnotations;
using FireForce.Shared.Enums;
using FireForce.Shared.Enums.Salidas;

namespace FireForce.Shared.DTOs.Salidas
{
    // Los datos específicos de cada tipo de emergencia. Cada clase corresponde a un subtipo de
    // Salida en la base. Los campos que la base exige son obligatorios: sin ellos, la salida
    // no se podía guardar.

    /// <summary>Lo común a todos los incendios.</summary>
    public class DatosDeIncendio : DatosDeSalida
    {
        public bool DeteccionAutomatica { get; set; }
        public bool Extintor { get; set; }
        public bool Hidrante { get; set; }
        [EnumDataType(typeof(TipoCausaIncendio))]
        public TipoCausaIncendio SuperficieAfectadaCausa { get; set; }

        [Required]
        [EnumDataType(typeof(TipoEvacuacion))]
        public TipoEvacuacion TipoEvacuacion { get; set; } = TipoEvacuacion.NoEvacuo;

        [Required(ErrorMessage = "Elegí la unidad de la superficie afectada.")]
        [EnumDataType(typeof(TipoSuperficie))]
        public TipoSuperficie? TipoSuperficieAfectada { get; set; }
        public double? SuperficieAfectadaIncendio { get; set; }
        public string? DetalleSuperficieAfectadaIncendio { get; set; }
        [EnumDataType(typeof(TipoIncendioAbertura))]
        public TipoIncendioAbertura? TipoAbertura { get; set; }

        [StringLength(255)]
        public string? OtraAbertura { get; set; }

        [EnumDataType(typeof(TipoIncendioTecho))]
        public TipoIncendioTecho? TipoTecho { get; set; }

        [StringLength(255)]
        public string? OtroTecho { get; set; }

        [EnumDataType(typeof(TipoMaterialPiso))]
        public TipoMaterialPiso? TipoMaterialPiso { get; set; }

        [StringLength(255)]
        public string? OtroMaterialPiso { get; set; }

        public string? NombreEstablecimiento { get; set; }
        public int? CantidadPisos { get; set; }
        public int? PisoAfectado { get; set; }
        public int? CantidadAmbientes { get; set; }
    }

    public class DatosDeIncendioComercio : DatosDeIncendio
    {
        [Required]
        [EnumDataType(typeof(TipoLugarComercioIncendio))]
        public TipoLugarComercioIncendio TipoLugar { get; set; }
    }

    public class DatosDeIncendioEstablecimientoEducativo : DatosDeIncendio
    {
        [Required]
        [EnumDataType(typeof(TipoIncendioEstablecimientoEducativo))]
        public TipoIncendioEstablecimientoEducativo TipoLugar { get; set; }
    }

    public class DatosDeIncendioEstablecimientoPublico : DatosDeIncendio
    {
        [Required]
        [EnumDataType(typeof(TipoIncendioEstablecimientoPublico))]
        public TipoIncendioEstablecimientoPublico? TipoLugar { get; set; }
    }

    public class DatosDeIncendioForestal : DatosDeIncendio
    {
        [Required]
        [EnumDataType(typeof(TipoIncendioForestal))]
        public TipoIncendioForestal TipoLugar { get; set; }
    }

    public class DatosDeIncendioHospitalesYClinicas : DatosDeIncendio
    {
        [Required]
        [EnumDataType(typeof(TipoIncendioHospitalesYClinicas))]
        public TipoIncendioHospitalesYClinicas TipoLugar { get; set; }
    }

    public class DatosDeIncendioIndustria : DatosDeIncendio
    {
        [Required]
        [EnumDataType(typeof(TipoIncendioIndustria))]
        public TipoIncendioIndustria TipoLugar { get; set; }
    }

    public class DatosDeIncendioVivienda : DatosDeIncendio
    {
        [Required]
        [EnumDataType(typeof(TipoIncendioVivienda))]
        public TipoIncendioVivienda TipoLugar { get; set; }
    }

    public class DatosDeIncendioAeronaves : DatosDeIncendio
    {
        [Required]
        [EnumDataType(typeof(TipoIncendioAeronaves))]
        public TipoIncendioAeronaves TipoAeronave { get; set; }
    }

    public class DatosDeIncendioOtro : DatosDeIncendio
    {
        [Required]
        [EnumDataType(typeof(TipoIncendioOtro))]
        public TipoIncendioOtro OtroIncendio { get; set; }
    }

    public class DatosDeMaterialPeligroso : DatosDeSalida
    {
        [Required]
        [EnumDataType(typeof(CategoriaMaterialPeligroso))]
        public CategoriaMaterialPeligroso? Tipo { get; set; }

        public int CantidadSustancias { get; set; }
        public string? Sustancias { get; set; }
        public bool Controlada { get; set; }
        public bool Venteo { get; set; }
        public bool DilucionDeVapores { get; set; }
        public bool Neutralizacion { get; set; }
        public bool Trasvase { get; set; }
        public bool OtraAccionesMateriales { get; set; }

        [StringLength(255)]
        public string? DetallesAccionesMateriales { get; set; }

        [Required(ErrorMessage = "Elegí la evacuación.")]
        [EnumDataType(typeof(TipoEvacuacion))]
        public TipoEvacuacion? Evacuacion { get; set; }
        public bool Descontaminacion { get; set; }
        public bool Confinamiento { get; set; }
        public bool SinAccion { get; set; }
        public bool OtraAccionesPersonas { get; set; }

        [StringLength(255)]
        public string? DetallesAccionesPersonas { get; set; }

        [Required(ErrorMessage = "Elegí la superficie.")]
        [EnumDataType(typeof(TipoSuperficie))]
        public TipoSuperficie? TipoSuperficie { get; set; }

        [Required(ErrorMessage = "La cantidad es obligatoria.")]
        public int? Cantidad { get; set; }

        [Required(ErrorMessage = "Elegí la situación.")]
        [EnumDataType(typeof(TipoSituacionExplosion))]
        public TipoSituacionExplosion? TipoSituacion { get; set; }
    }

    public class DatosDeAccidente : DatosDeSalida
    {
        [Required]
        [EnumDataType(typeof(TipoAccidente))]
        public TipoAccidente? Tipo { get; set; } = TipoAccidente.Transito;

        [Required(ErrorMessage = "Elegí las condiciones climáticas.")]
        [EnumDataType(typeof(TipoCondicionesClimaticas))]
        public TipoCondicionesClimaticas? CondicionesClimaticas { get; set; }
    }

    public class DatosDeFactorClimatico : DatosDeSalida
    {
        [Required]
        [EnumDataType(typeof(TipoFactoresClimaticos))]
        public TipoFactoresClimaticos Tipo { get; set; }

        [Required(ErrorMessage = "Elegí la evacuación.")]
        [EnumDataType(typeof(TipoEvacuacion))]
        public TipoEvacuacion? Evacuacion { get; set; }

        [Required(ErrorMessage = "Elegí la superficie.")]
        [EnumDataType(typeof(TipoSuperficie))]
        public TipoSuperficie? Superficie { get; set; }

        [Required(ErrorMessage = "La cantidad afectada es obligatoria.")]
        public int? CantidadAfectada { get; set; }
    }

    /// <summary>Lo común a los rescates.</summary>
    public abstract class DatosDeRescate : DatosDeSalida
    {
        public bool OtroLugar { get; set; } = false;
    }

    public class DatosDeRescatePersona : DatosDeRescate
    {
        [Required(ErrorMessage = "Elegí el lugar del rescate.")]
        [EnumDataType(typeof(TipoLugarRescatePersona))]
        public TipoLugarRescatePersona? TipoRescatePersona { get; set; }
    }

    public class DatosDeRescateAnimal : DatosDeRescate
    {
        [Required(ErrorMessage = "Elegí el lugar del rescate.")]
        [EnumDataType(typeof(TipoLugarRescateAnimal))]
        public TipoLugarRescateAnimal? TipoRescateAnimal { get; set; }
    }

    /// <summary>Lo común a los servicios especiales.</summary>
    public abstract class DatosDeServicioEspecial : DatosDeSalida
    {
        [EnumDataType(typeof(ServicioEspecialTipo))]
        public ServicioEspecialTipo Tipo { get; set; }
    }

    public class DatosDeServicioEspecialRepresentacion : DatosDeServicioEspecial
    {
        [Required]
        [EnumDataType(typeof(TipoServicioRepresentaciones))]
        public TipoServicioRepresentaciones TipoServicioRepresentacion { get; set; }

        [StringLength(255)]
        public string? OtroRepresentacion { get; set; }

        [Required]
        [EnumDataType(typeof(TipoOrganizacionBeneficiada))]
        public TipoOrganizacionBeneficiada TipoOrganizacion { get; set; }

        [StringLength(255)]
        public string? OtraOrganizacion { get; set; }
    }

    public class DatosDeServicioEspecialPrevencion : DatosDeServicioEspecial
    {
        [Required]
        [EnumDataType(typeof(TipoOrganizacionBeneficiada))]
        public TipoOrganizacionBeneficiada? TipoOrganizacion { get; set; }

        [Required]
        [EnumDataType(typeof(TipoServicioPrevencion))]
        public TipoServicioPrevencion? TipoPrevencion { get; set; }
    }

    public class DatosDeServicioEspecialCapacitacion : DatosDeServicioEspecial
    {
        [Required]
        [EnumDataType(typeof(TipoNivelCapacitacion))]
        public TipoNivelCapacitacion NivelDeCapacitacion { get; set; }

        [Required]
        [EnumDataType(typeof(TipoCapacitacion))]
        public TipoCapacitacion TipoCapacitacion { get; set; }

        [Required]
        public DateTime? DiaHora { get; set; }

        public TimeOnly? Duracion { get; set; }

        [StringLength(255)]
        public string? TipoCapacitacionOtra { get; set; }

        [StringLength(255)]
        public string? NivelDeCapacitacionOtro { get; set; }
    }

    public class DatosDeServicioEspecialColocacionDriza : DatosDeServicioEspecial
    {
        [EnumDataType(typeof(TipoIncendioEstablecimientoEducativo))]
        public TipoIncendioEstablecimientoEducativo? EstablecimientoEducativo { get; set; }
        [EnumDataType(typeof(TipoIncendioEstablecimientoPublico))]
        public TipoIncendioEstablecimientoPublico? EstablecimientoPublico { get; set; }

        [StringLength(255)]
        public string? NombreEstablecimiento { get; set; }

        [StringLength(255)]
        public string? Detalles { get; set; }
    }

    public class DatosDeServicioEspecialSuministroAgua : DatosDeServicioEspecial
    {
    }

    public class DatosDeServicioEspecialFalsaAlarma : DatosDeServicioEspecial
    {
    }

    public class DatosDeServicioEspecialRetiradoDeObito : DatosDeServicioEspecial
    {
    }

    public class DatosDeServicioEspecialColaboracionFuerzasSeguridad : DatosDeServicioEspecial
    {
        [Required]
        public List<int> ColaboracionFuerzasSeguridadIds { get; set; } = new();

        [StringLength(255)]
        public string? DetallesColaboFuerzasSeguridad { get; set; }
    }
}
