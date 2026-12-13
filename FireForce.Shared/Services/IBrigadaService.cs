using FireForce.Shared.DTOs.Brigadas;
using FireForce.Shared.Resultados;

namespace FireForce.Shared.Services
{
    /// <summary>
    /// Brigadas: grupos de bomberos con un encargado. Alta, edición, baja y consulta, y quiénes
    /// las integran. El nombre de una brigada no se repite.
    /// </summary>
    public interface IBrigadaService
    {
        /// <summary>Todas las brigadas, ordenadas por nombre.</summary>
        Task<IReadOnlyList<BrigadaParaLista>> ObtenerTodasAsync();

        /// <summary>
        /// Los datos de una brigada, listos para el formulario de edición, o el problema
        /// <c>brigadas.no-encontrada</c>.
        /// </summary>
        Task<Resultado<DatosDeBrigada>> ObtenerParaEditarAsync(int id);

        /// <summary>
        /// Da de alta una brigada y devuelve su id. Falla si los datos no son válidos, si el
        /// encargado no es un bombero o si ya existe otra con el mismo nombre.
        /// </summary>
        Task<Resultado<int>> AgregarAsync(DatosDeBrigada datos);

        /// <summary>Guarda el nombre y el encargado de una brigada, con las mismas reglas que el alta.</summary>
        Task<Resultado> EditarAsync(int id, DatosDeBrigada datos);

        /// <summary>Borra una brigada. Sus integrantes dejan de integrarla; los bomberos no se tocan.</summary>
        Task<Resultado> EliminarAsync(int id);

        /// <summary>Los integrantes de una brigada y los bomberos que se le pueden agregar.</summary>
        Task<Resultado<BrigadaParaIntegrantes>> ObtenerIntegrantesAsync(int brigadaId);

        /// <summary>
        /// Agrega bomberos a una brigada, todos o ninguno. Falla si alguno no existe, ya la integra
        /// o es su encargado.
        /// </summary>
        Task<Resultado> AgregarIntegrantesAsync(int brigadaId, IReadOnlyCollection<int> bomberoIds);

        /// <summary>Quita a un bombero de una brigada. Falla si no la integra.</summary>
        Task<Resultado> QuitarIntegranteAsync(int brigadaId, int bomberoId);
    }
}
