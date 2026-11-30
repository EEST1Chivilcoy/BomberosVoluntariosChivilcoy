using FireForce.Data.Models.Usuarios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace FireForce.Core.Controllers
{
    /// <summary>
    /// Cierre de sesión y rutas heredadas de cuando el único ingreso era Microsoft.
    /// El ingreso en sí está en <c>Pages/Cuenta/Ingresar</c>.
    /// </summary>
    [AllowAnonymous]
    public class AccountController : Controller
    {
        private readonly SignInManager<Usuario> _signInManager;

        public AccountController(SignInManager<Usuario> signInManager)
        {
            _signInManager = signInManager;
        }

        /// <summary>
        /// Ruta heredada: los enlaces y marcadores viejos siguen funcionando y llevan a la
        /// pantalla de ingreso.
        /// </summary>
        [HttpGet("MicrosoftIdentity/Account/SignIn")]
        public IActionResult IngresoHeredado([FromQuery] string? redirectUri) =>
            RedirectToPage("/Cuenta/Ingresar", new { returnUrl = redirectUri });

        /// <summary>
        /// Cierra la sesión del sistema. No cierra la sesión de Microsoft del navegador: esa cuenta
        /// es de la persona y la usa en otros servicios.
        /// </summary>
        [HttpGet("cuenta/salir")]
        [HttpGet("MicrosoftIdentity/Account/SignOut")]
        public async Task<IActionResult> Salir()
        {
            await _signInManager.SignOutAsync();
            return Redirect("/");
        }
    }
}
