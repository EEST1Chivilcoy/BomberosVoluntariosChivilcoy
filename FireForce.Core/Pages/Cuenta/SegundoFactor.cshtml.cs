using System.ComponentModel.DataAnnotations;
using FireForce.Core.Services.Cuentas;
using FireForce.Data.Models.Usuarios;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FireForce.Core.Pages.Cuenta
{
    /// <summary>
    /// Segundo paso del ingreso de una cuenta administrativa que ya tiene configurada la app de
    /// autenticación: pide el código de 6 dígitos o un código de recuperación.
    /// </summary>
    [AllowAnonymous]
    public class SegundoFactorModel : PageModel
    {
        private readonly SignInManager<Usuario> _signInManager;
        private readonly UserManager<Usuario> _userManager;

        public SegundoFactorModel(SignInManager<Usuario> signInManager, UserManager<Usuario> userManager)
        {
            _signInManager = signInManager;
            _userManager = userManager;
        }

        [BindProperty]
        public DatosDeSegundoFactor Datos { get; set; } = new();

        public string ReturnUrl { get; private set; } = RutasDeRetorno.PorDefecto;

        public string? Error { get; private set; }

        public async Task<IActionResult> OnGetAsync(string? returnUrl = null)
        {
            ReturnUrl = RutasDeRetorno.Normalizar(returnUrl, Request);

            var usuario = await _signInManager.GetTwoFactorAuthenticationUserAsync();
            if (usuario is null)
                return RedirectToPage("/Cuenta/Ingresar", new { returnUrl = ReturnUrl });

            // El cambio de la contraseña temporal va antes que este paso.
            if (await SegundoFactorPendiente.FaltaCambiarContrasenaAsync(HttpContext, usuario))
                return RedirectToPage("/Cuenta/CambiarContrasena", new { returnUrl = ReturnUrl });

            if (!usuario.TwoFactorEnabled)
                return RedirectToPage("/Cuenta/ConfigurarSegundoFactor", new { returnUrl = ReturnUrl });

            return Page();
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            ReturnUrl = RutasDeRetorno.Normalizar(returnUrl, Request);

            var usuario = await _signInManager.GetTwoFactorAuthenticationUserAsync();
            if (usuario is null)
                return RedirectToPage("/Cuenta/Ingresar", new { returnUrl = ReturnUrl });

            // El cambio de la contraseña temporal va antes que este paso.
            if (await SegundoFactorPendiente.FaltaCambiarContrasenaAsync(HttpContext, usuario))
                return RedirectToPage("/Cuenta/CambiarContrasena", new { returnUrl = ReturnUrl });

            if (!ModelState.IsValid)
                return Page();

            if (await _userManager.IsLockedOutAsync(usuario))
            {
                Error = "La cuenta quedó bloqueada por varios intentos fallidos. Probá de nuevo en 15 minutos.";
                return Page();
            }

            var proveedor = await SegundoFactorPendiente.ProveedorAsync(HttpContext);
            var codigo = Datos.Codigo.Replace(" ", string.Empty).Replace("-", string.Empty);

            // 6 dígitos es el código de la app; cualquier otra cosa se prueba como código de
            // recuperación (que se gasta al usarlo).
            var esCodigoDeApp = codigo.Length == 6 && codigo.All(char.IsDigit);
            bool valido;

            if (esCodigoDeApp)
            {
                valido = await _userManager.VerifyTwoFactorTokenAsync(
                    usuario, _userManager.Options.Tokens.AuthenticatorTokenProvider, codigo);
            }
            else
            {
                var canje = await _userManager.RedeemTwoFactorRecoveryCodeAsync(usuario, NormalizarCodigoDeRecuperacion(Datos.Codigo));
                valido = canje.Succeeded;
            }

            if (!valido)
            {
                // Los códigos fallidos cuentan para el mismo bloqueo que las contraseñas fallidas.
                await _userManager.AccessFailedAsync(usuario);
                Error = "El código no es correcto.";
                return Page();
            }

            await _userManager.ResetAccessFailedCountAsync(usuario);
            await HttpContext.SignOutAsync(IdentityConstants.TwoFactorUserIdScheme);

            await _signInManager.SignInWithClaimsAsync(
                usuario, isPersistent: false,
                SegundoFactorPendiente.ClaimsDeSesion(proveedor, conSegundoFactor: true));

            if (Datos.RecordarDispositivo && esCodigoDeApp)
                await _signInManager.RememberTwoFactorClientAsync(usuario);

            return LocalRedirect(ReturnUrl);
        }

        public class DatosDeSegundoFactor
        {
            [Required(ErrorMessage = "Ingresá el código.")]
            [StringLength(20, ErrorMessage = "El código es demasiado largo.")]
            public string Codigo { get; set; } = string.Empty;

            public bool RecordarDispositivo { get; set; }
        }

        /// <summary>
        /// Deja el código de recuperación como lo genera Identity (<c>ABCDE-FGHIJ</c>), para que
        /// escribirlo en minúsculas, con espacios o sin el guion no cuente como un intento fallido.
        /// </summary>
        internal static string NormalizarCodigoDeRecuperacion(string codigo)
        {
            var limpio = new string(codigo.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
            return limpio.Length == 10 ? $"{limpio[..5]}-{limpio[5..]}" : limpio;
        }
    }
}
