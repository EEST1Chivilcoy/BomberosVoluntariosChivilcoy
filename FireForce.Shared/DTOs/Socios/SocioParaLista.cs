using FireForce.Shared.Enums.Discriminadores;
using FireForce.Shared.Enums.Socios;
using FireForce.Shared.Extensions;

namespace FireForce.Shared.DTOs.Socios
{
    /// <summary>Un socio, con lo que muestra la lista de Socios.</summary>
    public sealed record SocioParaLista
    {
        public int Id { get; init; }
        public int NroSocio { get; init; }

        /// <summary>Nombre y apellido (las empresas solo tienen nombre).</summary>
        public string NombreYApellidoSiVa { get; init; } = string.Empty;

        public string? DocumentoOCUIT { get; init; }
        public TipoSocio Tipo { get; init; }
        public Zona Zona { get; init; }
        public TipoEstadoSocio Estado { get; init; }

        public string ZonaParaMostrar => Zona.GetDisplayName();
        public string TipoParaMostrar => Tipo.GetDisplayName();
        public string EstadoParaMostrar => Estado.GetDisplayName();
    }
}
