using System.Security.Claims;
using FireForce.Data.Models.Usuarios;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;

namespace FireForce.Core.Services.Cuentas
{
    /// <summary>
    /// Estado intermedio del ingreso: la persona ya pasó el primer factor (contraseña o Microsoft)
    /// pero su cuenta es administrativa y todavía falta el segundo.
    /// </summary>
    /// <remarks>
    /// Se guarda en la cookie de dos factores de Identity, con el mismo formato que usa
    /// <c>SignInManager</c>, así las páginas de segundo factor pueden usar sus métodos estándar
    /// (<c>GetTwoFactorAuthenticationUserAsync</c>, <c>TwoFactorAuthenticatorSignInAsync</c>).
    /// Esa cookie dura pocos minutos y no da acceso a nada por sí sola.
    /// </remarks>
    public static class SegundoFactorPendiente
    {
        /// <summary>Valor del claim <c>amr</c> que indica que hubo un segundo factor.</summary>
        public const string Mfa = "mfa";

        /// <summary>
        /// Deja anotado quién está a mitad del ingreso.
        /// </summary>
        /// <param name="proveedor">
        /// Con qué entró: <c>null</c> si fue con contraseña, o el nombre del proveedor externo.
        /// </param>
        public static Task GuardarAsync(HttpContext http, Usuario usuario, string? proveedor)
        {
            var identidad = new ClaimsIdentity(IdentityConstants.TwoFactorUserIdScheme);
            identidad.AddClaim(new Claim(ClaimTypes.Name, usuario.Id.ToString()));

            if (proveedor is not null)
                identidad.AddClaim(new Claim(ClaimTypes.AuthenticationMethod, proveedor));

            return http.SignInAsync(IdentityConstants.TwoFactorUserIdScheme, new ClaimsPrincipal(identidad));
        }

        /// <summary>Con qué proveedor empezó el ingreso que está pendiente (<c>null</c> = contraseña).</summary>
        public static async Task<string?> ProveedorAsync(HttpContext http)
        {
            var resultado = await http.AuthenticateAsync(IdentityConstants.TwoFactorUserIdScheme);
            return resultado.Principal?.FindFirstValue(ClaimTypes.AuthenticationMethod);
        }

        /// <summary>
        /// Indica si a quien está a mitad del ingreso todavía le falta cambiar la contraseña
        /// temporal. Ese paso va antes que el segundo factor, y la misma cookie sirve para los
        /// dos: las páginas de segundo factor tienen que preguntarlo antes de emitir la sesión,
        /// porque se pueden abrir escribiendo la dirección a mano.
        /// </summary>
        public static async Task<bool> FaltaCambiarContrasenaAsync(HttpContext http, Usuario usuario) =>
            usuario.DebeCambiarContrasena && await ProveedorAsync(http) is null;

        /// <summary>
        /// Indica si Microsoft informó que la persona completó un segundo factor. Sale del claim
        /// opcional <c>amr</c> del ID token, que hay que tener habilitado en el app registration.
        /// </summary>
        public static bool MicrosoftHizoMfa(ClaimsPrincipal identidadMicrosoft) =>
            identidadMicrosoft.FindAll("amr")
                .Concat(identidadMicrosoft.FindAll("http://schemas.microsoft.com/claims/authnmethodsreferences"))
                .Any(c => string.Equals(c.Value, Mfa, StringComparison.OrdinalIgnoreCase));

        /// <summary>Claims que lleva la sesión cuando el ingreso incluyó un segundo factor.</summary>
        public static IEnumerable<Claim> ClaimsDeSesion(string? proveedor, bool conSegundoFactor)
        {
            // "pwd" cuando fue con contraseña; el nombre del proveedor cuando fue externo.
            yield return new Claim(ClaimTypes.AuthenticationMethod, proveedor ?? "pwd");

            if (conSegundoFactor)
                yield return new Claim("amr", Mfa);
        }
    }
}
