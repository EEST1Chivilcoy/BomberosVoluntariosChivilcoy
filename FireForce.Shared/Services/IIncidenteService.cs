using FireForce.Shared.DTOs.Incidentes;
using FireForce.Shared.DTOs.Selectores;
using FireForce.Shared.Resultados;

namespace FireForce.Shared.Services
{
    /// <summary>
    /// El ciclo de vida de un incidente: alta, aprobación, rechazo, derivación mediante tareas y la
    /// bitácora de movimientos.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Las tareas se manejan desde acá y no desde un servicio aparte porque no tienen vida propia:
    /// existen siempre dentro de un incidente y derivar toca el incidente y la tarea en la misma
    /// operación.
    /// </para>
    /// <para>
    /// La autoridad sobre un incidente sin resolver la tiene el encargado <b>actual</b> del móvil o
    /// de la dependencia afectada, y la de una tarea, el encargado actual de la dependencia que la
    /// recibió: si cambia el encargado, los pendientes pasan al nuevo. Si el móvil se quedó sin
    /// encargado, la conserva el que tenía el incidente. Quien actúa sale de la sesión, nunca de
    /// la pantalla.
    /// </para>
    /// </remarks>
    public interface IIncidenteService
    {
        /// <summary>Todos los incidentes, del más reciente al más antiguo.</summary>
        Task<IReadOnlyList<IncidenteParaLista>> ObtenerTodosAsync();

        /// <summary>
        /// Un incidente con sus tareas, su bitácora y las acciones que puede hacer quien lo mira, o
        /// el problema <see cref="CodigosDeIncidentes.NoEncontrado"/>.
        /// </summary>
        Task<Resultado<IncidenteDetalle>> ObtenerDetalleAsync(int incidenteId);

        /// <summary>
        /// Quién está usando el módulo. Devuelve <c>null</c> si la cuenta no tiene una ficha de
        /// personal: puede mirar, pero no reportar ni resolver.
        /// </summary>
        Task<ActorDeIncidentes?> ObtenerActorAsync();

        /// <summary>Móviles y embarcaciones de la flota que tienen encargado asignado.</summary>
        Task<IReadOnlyList<MovilParaSelector>> ObtenerMovilesConEncargadoAsync();

        /// <summary>
        /// Registra un incidente y devuelve su id. El solicitante es quien tiene la sesión iniciada
        /// y el encargado sale del móvil o de la dependencia afectada.
        /// </summary>
        Task<Resultado<int>> RegistrarAsync(DatosDeIncidente datos);

        /// <summary>
        /// Aprueba el incidente y otorga al solicitante las firmas indicadas. Solo lo hace su
        /// encargado, y no mientras tenga tareas abiertas.
        /// </summary>
        Task<Resultado> AprobarAsync(int incidenteId, DatosDeResolucion datos);

        /// <summary>Rechaza el incidente, sin firmas. Mismas condiciones que aprobar.</summary>
        Task<Resultado> RechazarAsync(int incidenteId, DatosDeResolucion datos);

        /// <summary>
        /// Deriva el incidente, o una de sus tareas, a otra dependencia creando una tarea, y
        /// devuelve su id. Deriva el encargado del incidente o, si hay tarea padre, el de esa tarea.
        /// </summary>
        Task<Resultado<int>> DerivarAsync(int incidenteId, DatosDeDerivacion datos);

        /// <summary>Cambia el estado de una tarea y lo registra en la bitácora. Solo lo hace su encargado.</summary>
        Task<Resultado> CambiarEstadoDeTareaAsync(int tareaId, DatosDeCambioDeEstado datos);
    }
}
