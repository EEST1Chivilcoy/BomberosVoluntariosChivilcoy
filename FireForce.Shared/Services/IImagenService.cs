using FireForce.Shared.DTOs;

namespace FireForce.Shared.Services
{
    /// <summary>Las fotos que sirve el sistema y la foto de cada usuario.</summary>
    public interface IImagenService
    {
        /// <summary>Una imagen cualquiera por su id, o <c>null</c> si no existe.</summary>
        Task<ImagenResultado?> ObtenerImagenAsync(int id);

        /// <summary>
        /// La foto de una persona que muestra el sitio público: un bombero del cuerpo activo o de
        /// la reserva, o un miembro activo de la comisión directiva. Cualquier otra imagen devuelve
        /// <c>null</c>.
        /// </summary>
        /// <remarks>
        /// El criterio es el de <c>ISitioPublicoService.ObtenerPersonalAsync</c>: si cambia ahí,
        /// tiene que cambiar acá.
        /// </remarks>
        Task<ImagenResultado?> ObtenerFotoDelSitioPublicoAsync(int id);

        /// <summary>
        /// Guarda la foto de un usuario: reemplaza la que tenía o crea una nueva. Quien la llama
        /// ya comprobó el permiso y el formato.
        /// </summary>
        Task GuardarFotoDeUsuarioAsync(int usuarioId, string nombreImagen, string tipoImagen, string base64);
    }
}
