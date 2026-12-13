using FireForce.Shared.Enums.Discriminadores;
using FireForce.Shared.Enums.Socios;
using FireForce.Shared.Extensions;

namespace FireForce.Shared.DTOs.Socios
{
    /// <summary>Todos los datos de un socio, para la ficha de consulta.</summary>
    public sealed record SocioDetalle
    {
        public int Id { get; init; }
        public TipoSocio Tipo { get; init; }
        public int NroSocio { get; init; }
        public string? Nombre { get; init; }

        /// <summary>Solo de las personas.</summary>
        public string? Apellido { get; init; }

        /// <summary>El documento de una persona o el CUIT de una empresa.</summary>
        public string? DocumentoOCUIT { get; init; }

        /// <summary>Solo de las personas.</summary>
        public DateTime? FechaNacimiento { get; init; }

        public string? Direccion { get; init; }
        public string? DireccionSecundaria { get; init; }
        public string? NotaAdicional { get; init; }
        public Zona? Zona { get; init; }
        public DateTime? FechaIngreso { get; init; }
        public string? Ocupacion { get; init; }
        public string? Telefono { get; init; }
        public string? Email { get; init; }
        public double MontoCuota { get; init; }
        public FrecuenciaPago? FrecuenciaDePago { get; init; }
        public FormaDePago? FormaPago { get; init; }
        public TipoEstadoSocio? EstadoSocio { get; init; }

        public bool EsPersona => Tipo == TipoSocio.Persona;
        public string? ZonaParaMostrar => Zona?.GetDisplayName();
        public string? FrecuenciaDePagoParaMostrar => FrecuenciaDePago?.GetDisplayName();
        public string? FormaPagoParaMostrar => FormaPago?.GetDisplayName();
        public string? EstadoParaMostrar => EstadoSocio?.GetDisplayName();

        /// <summary>Edad en años cumplidos al día de hoy, si se cargó la fecha de nacimiento.</summary>
        public int? Edad
        {
            get
            {
                if (FechaNacimiento is not DateTime nacimiento)
                    return null;
                var hoy = DateTime.Today;
                var anios = hoy.Year - nacimiento.Year;
                if (nacimiento.Date > hoy.AddYears(-anios))
                    anios--;
                return anios;
            }
        }
    }
}
