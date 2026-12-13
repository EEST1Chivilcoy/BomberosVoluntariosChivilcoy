using FireForce.Shared.DTOs.Dependencias;
using FireForce.Shared.DTOs.Selectores;
using FireForce.Shared.Resultados;

namespace FireForce.Shared.Services
{
    /// <summary>
    /// Alta, edición, baja y consulta de las dependencias, y sus integrantes. Toda dependencia
    /// tiene un encargado, que no figura además como integrante.
    /// </summary>
    /// <remarks>
    /// Lleva otro nombre que el servicio anterior, <c>FireForce.Client.Services.IDependenciaService</c>,
    /// que conserva para Equipos autónomos sus dos métodos hasta la tanda de cierre: con el mismo
    /// nombre, un archivo que importa los dos espacios de nombres no compila.
    /// </remarks>
    public interface IDependenciaAbmService
    {
        /// <summary>Todas las dependencias, ordenadas por nombre.</summary>
        Task<IReadOnlyList<DependenciaParaLista>> ObtenerTodasAsync();

        /// <summary>
        /// Los datos de una dependencia, listos para el formulario de edición, o el problema
        /// <c>dependencias.no-encontrada</c>.
        /// </summary>
        Task<Resultado<DatosDeDependencia>> ObtenerParaEditarAsync(int id);

        /// <summary>La dependencia con sus integrantes, o el problema <c>dependencias.no-encontrada</c>.</summary>
        Task<Resultado<DependenciaDetalle>> ObtenerDetalleAsync(int id);

        /// <summary>
        /// Los bomberos que se pueden sumar a la dependencia: todos menos el encargado y los que
        /// ya la integran, ordenados por apellido y nombre.
        /// </summary>
        Task<Resultado<IReadOnlyList<BomberoParaSelector>>> ObtenerCandidatosAsync(int id);

        /// <summary>Da de alta una dependencia y devuelve su id.</summary>
        Task<Resultado<int>> AgregarAsync(DatosDeDependencia datos);

        /// <summary>
        /// Guarda los cambios de una dependencia. Si el encargado nuevo era integrante, deja de
        /// serlo. Los incidentes y las tareas pendientes pasan al encargado nuevo sin hacer nada
        /// acá: Incidentes comprueba la autoridad contra el encargado actual.
        /// </summary>
        Task<Resultado> EditarAsync(int id, DatosDeDependencia datos);

        /// <summary>
        /// Elimina una dependencia y sus integrantes. Falla con <c>dependencias.en-uso</c> si tiene
        /// incidentes, tareas o movimientos de equipos autónomos registrados.
        /// </summary>
        Task<Resultado> EliminarAsync(int id);

        /// <summary>Suma integrantes a la dependencia. Si uno no se puede sumar, no se suma ninguno.</summary>
        Task<Resultado> AgregarIntegrantesAsync(int id, IReadOnlyCollection<int> bomberoIds);

        /// <summary>Quita un integrante de la dependencia.</summary>
        Task<Resultado> QuitarIntegranteAsync(int id, int bomberoId);
    }
}
