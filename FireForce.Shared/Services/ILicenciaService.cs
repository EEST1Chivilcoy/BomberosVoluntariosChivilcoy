using FireForce.Shared.DTOs.Licencias;
using FireForce.Shared.Resultados;

namespace FireForce.Shared.Services
{
    /// <summary>
    /// Licencias del personal. Una licencia nace pendiente y se aprueba o se rechaza una sola vez.
    /// </summary>
    /// <remarks>
    /// Una licencia pendiente cuyo primer día ya pasó se rechaza sola: el servicio lo aplica antes
    /// de listar y antes de aprobar o rechazar, así nunca se aprueba una licencia vencida.
    /// </remarks>
    public interface ILicenciaService
    {
        /// <summary>
        /// Todas las licencias, de la que empieza más tarde a la que empezó antes. Antes de leerlas
        /// rechaza las pendientes vencidas.
        /// </summary>
        Task<IReadOnlyList<LicenciaParaLista>> ObtenerTodasAsync();

        /// <summary>Registra una licencia nueva, pendiente de aprobación.</summary>
        /// <returns>El identificador de la licencia creada.</returns>
        Task<Resultado<int>> RegistrarAsync(DatosDeLicencia datos);

        /// <summary>
        /// Aprueba una licencia pendiente. Si ya no está pendiente devuelve un conflicto con
        /// <see cref="CodigosDeLicencias.YaResuelta"/>.
        /// </summary>
        Task<Resultado> AprobarAsync(int licenciaId);

        /// <summary>
        /// Rechaza una licencia pendiente con su motivo. Si ya no está pendiente devuelve un
        /// conflicto con <see cref="CodigosDeLicencias.YaResuelta"/>.
        /// </summary>
        Task<Resultado> RechazarAsync(int licenciaId, DatosDeRechazoDeLicencia datos);
    }
}
