using FireForce.Shared.DTOs.PartesVehiculo;
using FireForce.Shared.Resultados;

namespace FireForce.Shared.Services
{
    /// <summary>
    /// Alta, edición y consulta de las partes de vehículo (las piezas de un móvil o de una
    /// embarcación). Una parte no se repite: no puede haber dos con el mismo nombre y la misma
    /// categoría.
    /// </summary>
    public interface IParteVehiculoService
    {
        /// <summary>Todas las partes, ordenadas por nombre.</summary>
        Task<IReadOnlyList<ParteVehiculoParaLista>> ObtenerTodasAsync();

        /// <summary>
        /// Los datos de una parte, listos para el formulario de edición, o el problema
        /// <c>partes-vehiculo.no-encontrada</c>.
        /// </summary>
        Task<Resultado<DatosDeParteVehiculo>> ObtenerParaEditarAsync(int id);

        /// <summary>
        /// Da de alta una parte y devuelve su id. Falla si los datos no son válidos o si ya existe
        /// una parte con el mismo nombre y la misma categoría (<c>partes-vehiculo.nombre-repetido</c>).
        /// </summary>
        Task<Resultado<int>> AgregarAsync(DatosDeParteVehiculo datos);

        /// <summary>
        /// Guarda los cambios de una parte. Falla si los datos no son válidos, si la parte no existe
        /// o si el cambio la vuelve igual a otra.
        /// </summary>
        Task<Resultado> EditarAsync(int id, DatosDeParteVehiculo datos);
    }
}
