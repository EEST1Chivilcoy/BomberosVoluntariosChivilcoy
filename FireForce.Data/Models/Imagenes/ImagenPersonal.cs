using System.ComponentModel.DataAnnotations;
using FireForce.Data.Models.Usuarios;

namespace FireForce.Data.Models.Imagenes
{
    /// <summary>
    /// Foto de una persona. Es del usuario, no de la ficha: se carga una sola vez.
    /// </summary>
    public class ImagenPersonal : Imagen
    {
        /// <summary>
        /// Persona a la que pertenece la foto.
        /// </summary>
        public int UsuarioId { get; set; }

        /// <inheritdoc cref="UsuarioId"/>
        public Usuario Usuario { get; set; } = null!;
    }
}
