using FireForce.Shared.DTOs.Comunicaciones;
using FireForce.Shared.Resultados;

namespace FireForce.Shared.Services
{
    /// <summary>
    /// Alta, edición, baja y asignación de los equipos de comunicación (handies). El número de
    /// equipo no se repite. Un equipo se asigna a un bombero o a un móvil, no a los dos, y cada
    /// bombero o móvil tiene a lo sumo un equipo.
    /// </summary>
    public interface IComunicacionService
    {
        /// <summary>Todos los equipos, ordenados por número de equipo.</summary>
        Task<IReadOnlyList<ComunicacionParaLista>> ObtenerTodasAsync();

        /// <summary>
        /// Los datos de un equipo, listos para el formulario de edición, o el problema
        /// <c>comunicaciones.no-encontrada</c>.
        /// </summary>
        Task<Resultado<DatosDeComunicacion>> ObtenerParaEditarAsync(int id);

        /// <summary>
        /// Los bomberos y los móviles a los que se puede asignar el equipo: los que no tienen
        /// otro, más el que ya lo tiene si se indica el equipo.
        /// </summary>
        Task<OpcionesDeAsignacion> ObtenerOpcionesDeAsignacionAsync(int? id);

        /// <summary>Da de alta un equipo y devuelve su id.</summary>
        Task<Resultado<int>> AgregarAsync(DatosDeComunicacion datos);

        /// <summary>
        /// Guarda los cambios de un equipo, incluida su asignación: con
        /// <see cref="AsignacionDeEquipo.Ninguna"/> deja de estar asignado.
        /// </summary>
        Task<Resultado> EditarAsync(int id, DatosDeComunicacion datos);

        /// <summary>Elimina un equipo. Si estaba asignado, el bombero o el móvil quedan sin equipo.</summary>
        Task<Resultado> EliminarAsync(int id);

        /// <summary>Quita la asignación del equipo, sin cambiar sus demás datos.</summary>
        Task<Resultado> DesasignarAsync(int id);
    }
}
