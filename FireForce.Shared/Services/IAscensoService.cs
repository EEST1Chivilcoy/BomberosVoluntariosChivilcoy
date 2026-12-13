using FireForce.Shared.DTOs.Ascensos;
using FireForce.Shared.Resultados;

namespace FireForce.Shared.Services
{
    /// <summary>
    /// Ascensos de los bomberos. Es el único lugar donde cambia el grado de un bombero: toda ficha
    /// nace con el grado más bajo y cada ascenso, que sube un grado por vez, queda registrado como
    /// bitácora.
    /// </summary>
    public interface IAscensoService
    {
        /// <summary>Todos los ascensos, del más reciente al más antiguo.</summary>
        Task<IReadOnlyList<AscensoParaLista>> ObtenerTodosAsync();

        /// <summary>Todos los bomberos, ordenados por apellido y nombre, con su grado actual y el siguiente.</summary>
        Task<IReadOnlyList<BomberoParaAscenso>> ObtenerBomberosAsync();

        /// <summary>Registra un ascenso y cambia el grado del bombero, en la misma operación.</summary>
        /// <returns>El identificador del ascenso creado.</returns>
        Task<Resultado<int>> RegistrarAsync(DatosDeAscenso datos);
    }
}
