using FireForce.Shared.DTOs.Selectores;

namespace FireForce.Shared.Services
{
    /// <summary>
    /// Listas para llenar los <c>Select</c> que eligen un bombero, un móvil o una dependencia,
    /// desde cualquier módulo.
    /// </summary>
    /// <remarks>
    /// Devuelven todos los registros, sin filtros propios de un módulo: el que necesita, por
    /// ejemplo, solo los bomberos en actividad o los móviles sin equipo de comunicación filtra la
    /// lista o pide su propio método a su servicio.
    /// </remarks>
    public interface ISelectorService
    {
        /// <summary>Todos los bomberos, ordenados por apellido y nombre.</summary>
        Task<IReadOnlyList<BomberoParaSelector>> ObtenerBomberosAsync();

        /// <summary>Todos los móviles y embarcaciones, ordenados por número de móvil.</summary>
        Task<IReadOnlyList<MovilParaSelector>> ObtenerMovilesAsync();

        /// <summary>Todas las dependencias, ordenadas por nombre.</summary>
        Task<IReadOnlyList<DependenciaParaSelector>> ObtenerDependenciasAsync();
    }
}
