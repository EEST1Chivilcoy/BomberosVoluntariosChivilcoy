using System.ComponentModel.DataAnnotations;
using FireForce.Data.Models.Personas.Personal;
using Microsoft.AspNetCore.Identity;

namespace FireForce.Data.Models.Usuarios
{
    /// <summary>
    /// Cuenta con la que una persona inicia sesión en el sistema (ASP.NET Core Identity).
    /// </summary>
    /// <remarks>
    /// El nombre de usuario (<see cref="IdentityUser{TKey}.UserName"/>) es el DNI. Una misma cuenta
    /// puede tener más de una ficha de <see cref="Personal"/>: un ex bombero que hoy integra la
    /// comisión directiva conserva las dos fichas con el mismo documento. También puede no tener
    /// ninguna, como las cuentas de quienes administran el sistema sin ser personal del cuartel.
    /// </remarks>
    public class Usuario : IdentityUser<int>
    {
        /// <summary>
        /// Nombre que se muestra en pantalla. El DNI es solo para ingresar: nunca se muestra.
        /// </summary>
        [StringLength(255)]
        public string NombreParaMostrar { get; set; } = string.Empty;

        /// <summary>
        /// Indica que la contraseña fue asignada por secretaría y debe cambiarse en el próximo ingreso.
        /// </summary>
        public bool DebeCambiarContrasena { get; set; }

        /// <summary>
        /// Fichas de personal que pertenecen a esta cuenta.
        /// </summary>
        public List<Personal> Fichas { get; set; } = new();
    }
}
