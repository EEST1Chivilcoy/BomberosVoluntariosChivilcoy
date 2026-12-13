using FireForce.Shared.DTOs.SitioPublico;

namespace FireForce.Shared.Services
{
    /// <summary>
    /// Lo que muestran las páginas públicas, que abre cualquiera sin sesión. Devuelve solo lo que
    /// se muestra.
    /// </summary>
    public interface ISitioPublicoService
    {
        /// <summary>
        /// Los bomberos del cuerpo activo y de la reserva, los aspirantes y los miembros activos
        /// de la comisión directiva.
        /// </summary>
        /// <remarks>
        /// Quién aparece acá es lo mismo que decide qué fotos sirve sin sesión
        /// <c>IImagenService.ObtenerFotoDelSitioPublicoAsync</c>: si cambia uno, tiene que cambiar
        /// el otro.
        /// </remarks>
        Task<PersonalDelSitioPublico> ObtenerPersonalAsync();
    }
}
