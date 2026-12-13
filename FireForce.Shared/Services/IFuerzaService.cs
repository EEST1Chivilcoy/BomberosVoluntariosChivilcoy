using FireForce.Shared.DTOs.Fuerzas;
using FireForce.Shared.Resultados;

namespace FireForce.Shared.Services
{
    /// <summary>
    /// Alta, edición, baja y consulta de las fuerzas intervinientes: las otras instituciones que
    /// pueden participar en una salida. Una fuerza no se repite: no puede haber dos con el mismo
    /// nombre.
    /// </summary>
    /// <remarks>
    /// Reemplaza a <c>IFuerzaIntervinienteService</c> (<c>FireForce.Client.Services</c>), que
    /// conserva solo <c>ObtenerTodasLasFuerzasAsync</c> para los formularios de Salidas hasta la
    /// tanda de cierre. Se llama distinto para que los archivos que importan los dos namespaces no
    /// tengan una referencia ambigua.
    /// </remarks>
    public interface IFuerzaService
    {
        /// <summary>Todas las fuerzas, ordenadas por nombre.</summary>
        Task<IReadOnlyList<FuerzaParaLista>> ObtenerTodasAsync();

        /// <summary>
        /// Los datos de una fuerza, listos para el formulario de edición, o el problema
        /// <c>fuerzas.no-encontrada</c>.
        /// </summary>
        Task<Resultado<DatosDeFuerza>> ObtenerParaEditarAsync(int id);

        /// <summary>
        /// Da de alta una fuerza y devuelve su id. Falla si los datos no son válidos o si ya
        /// existe otra con el mismo nombre (<c>fuerzas.nombre-repetido</c>).
        /// </summary>
        Task<Resultado<int>> AgregarAsync(DatosDeFuerza datos);

        /// <summary>
        /// Guarda los cambios de una fuerza. Falla si los datos no son válidos, si la fuerza no
        /// existe o si el cambio la vuelve igual a otra.
        /// </summary>
        Task<Resultado> EditarAsync(int id, DatosDeFuerza datos);

        /// <summary>
        /// Borra una fuerza. Falla si no existe o si figura en alguna salida
        /// (<c>fuerzas.en-uso</c>).
        /// </summary>
        Task<Resultado> EliminarAsync(int id);
    }
}
