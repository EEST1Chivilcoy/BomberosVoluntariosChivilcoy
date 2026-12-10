using System.ComponentModel.DataAnnotations;
using FireForce.Data.Models.Usuarios;

namespace FireForce.Data.Models.Fichas.Componentes
{
    /// <summary>
    /// Representa los datos de contacto de una persona.
    /// </summary>
    public class Contacto
    {
        /// <summary>
        /// Identificador único del contacto.
        /// </summary>
        public int ContactoId { get; set; }

        /// <summary>
        /// Número de teléfono celular del contacto. Longitud máxima de 255 caracteres.
        /// </summary>
        [StringLength(255, ErrorMessage = "El número de celular no puede superar los 255 caracteres.")]
        [Phone(ErrorMessage = "El número de celular no tiene un formato válido.")]
        public string? TelefonoCel { get; set; }

        /// <summary>
        /// Número de teléfono laboral del contacto. Longitud máxima de 255 caracteres.
        /// </summary>
        [StringLength(255, ErrorMessage = "El número laboral no puede superar los 255 caracteres.")]
        [Phone(ErrorMessage = "El número laboral no tiene un formato válido.")]
        public string? TelefonoLaboral { get; set; }

        /// <summary>
        /// Dirección de correo electrónico del contacto. Longitud máxima de 255 caracteres.
        /// </summary>
        [StringLength(255, ErrorMessage = "El email no puede superar los 255 caracteres.")]
        [EmailAddress(ErrorMessage = "El email no tiene un formato válido.")]
        public string? Email { get; set; }

        /// <summary>
        /// Persona a la que pertenecen estos datos de contacto.
        /// </summary>
        public int UsuarioId { get; set; }

        /// <inheritdoc cref="UsuarioId"/>
        public Usuario Usuario { get; set; } = null!;
    }
}
