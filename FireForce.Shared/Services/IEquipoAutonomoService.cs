using FireForce.Shared.DTOs.EquiposAutonomos;
using FireForce.Shared.Resultados;

namespace FireForce.Shared.Services
{
    /// <summary>
    /// Equipos autónomos (equipos de respiración) y sus movimientos: alta, edición, listas y el
    /// registro de cada movimiento, que cambia el estado del equipo.
    /// </summary>
    public interface IEquipoAutonomoService
    {
        /// <summary>Todos los equipos, con el destino de su último movimiento.</summary>
        Task<IReadOnlyList<EquipoAutonomoParaLista>> ObtenerTodosAsync();

        /// <summary>El equipo para el formulario de edición, con las fechas tal como están ahora.</summary>
        Task<Resultado<DatosDeEquipoAutonomo>> ObtenerParaEditarAsync(int id);

        /// <summary>Da de alta un equipo, en stock. Devuelve su id.</summary>
        Task<Resultado<int>> AgregarAsync(DatosDeEquipoAutonomo datos);

        /// <summary>
        /// Edita los datos del equipo, incluidas las fechas de prueba hidráulica. Si un movimiento
        /// cambió esas fechas desde que se abrió el formulario, no guarda nada.
        /// </summary>
        Task<Resultado> EditarAsync(int id, DatosDeEquipoAutonomo datos);

        /// <summary>El equipo con su estado actual, para ofrecer los movimientos permitidos.</summary>
        Task<Resultado<EquipoParaMovimiento>> ObtenerParaMovimientoAsync(int id);

        /// <summary>Los movimientos del equipo, del más nuevo al más viejo.</summary>
        Task<IReadOnlyList<MovimientoDeEquipoParaLista>> ObtenerMovimientosAsync(int equipoId);

        /// <summary>
        /// Registra un movimiento y deja al equipo en el estado nuevo. El encargado es el bombero
        /// de la cuenta que lo registra.
        /// </summary>
        Task<Resultado> RegistrarMovimientoAsync(int equipoId, DatosDeMovimientoDeEquipo datos);
    }
}
