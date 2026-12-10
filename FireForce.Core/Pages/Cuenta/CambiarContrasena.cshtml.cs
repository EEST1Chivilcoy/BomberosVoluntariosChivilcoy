using System.ComponentModel.DataAnnotations;
using FireForce.Core.Services.Cuentas;
using FireForce.Data.Models.Usuarios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FireForce.Core.Pages.Cuenta
{
    /// <summary>
    /// Cambio de contraseña. Tiene dos usos:
    /// <list type="bullet">
    /// <item><b>Obligatorio</b>, a mitad del ingreso, cuando la contraseña es la temporal que
    /// entregó secretaría. La persona todavía no tiene sesión.</item>
    /// <item><b>Voluntario</b>, con la sesión iniciada. Pide la contraseña actual.</item>
    /// </list>
    /// </summary>
    [AllowAnonymous]
    public class CambiarContrasenaModel : PageModel
    {
        private readonly SignInManager<Usuario> _signInManager;
        private readonly UserManager<Usuario> _userManager;
        private readonly FlujoDeIngreso _flujo;

        public CambiarContrasenaModel(
            SignInManager<Usuario> signInManager, UserManager<Usuario> userManager, FlujoDeIngreso flujo)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _flujo = flujo;
        }

        [BindProperty]
        public DatosDeCambio Datos { get; set; } = new();

        public string ReturnUrl { get; private set; } = RutasDeRetorno.PorDefecto;

        public string? Error { get; private set; }

        public bool Cambiada { get; private set; }

        /// <summary><c>true</c> cuando es el cambio obligatorio de la contraseña temporal.</summary>
        public bool EsObligatorio { get; private set; }

        public async Task<IActionResult> OnGetAsync(string? returnUrl = null)
        {
            ReturnUrl = RutasDeRetorno.Normalizar(returnUrl, Request);
            return await ResolverUsuarioAsync() is null ? AlIngreso() : Page();
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            ReturnUrl = RutasDeRetorno.Normalizar(returnUrl, Request);

            var usuario = await ResolverUsuarioAsync();
            if (usuario is null)
                return AlIngreso();

            if (!EsObligatorio && string.IsNullOrEmpty(Datos.Actual))
                ModelState.AddModelError("Datos.Actual", "Ingresá tu contraseña actual.");

            if (!ModelState.IsValid)
                return Page();

            if (EsObligatorio)
            {
                if (await _userManager.CheckPasswordAsync(usuario, Datos.Nueva))
                {
                    Error = "La contraseña nueva tiene que ser distinta de la que te entregaron.";
                    return Page();
                }

                var token = await _userManager.GeneratePasswordResetTokenAsync(usuario);
                var resultado = await _userManager.ResetPasswordAsync(usuario, token, Datos.Nueva);

                if (!resultado.Succeeded)
                {
                    Error = string.Join(" ", resultado.Errors.Select(e => e.Description));
                    return Page();
                }

                usuario.DebeCambiarContrasena = false;
                await _userManager.UpdateAsync(usuario);

                // Sigue el ingreso donde había quedado: segundo factor si corresponde, o la sesión.
                return await _flujo.ContinuarAsync(this, usuario, proveedor: null, ReturnUrl);
            }

            if (!await _userManager.HasPasswordAsync(usuario))
            {
                Error = "Tu cuenta no tiene contraseña: ingresás con Microsoft. Si querés una, pedísela a secretaría.";
                return Page();
            }

            var cambio = await _userManager.ChangePasswordAsync(usuario, Datos.Actual!, Datos.Nueva);

            if (!cambio.Succeeded)
            {
                Error = string.Join(" ", cambio.Errors.Select(e => e.Description));
                return Page();
            }

            // Si la que tenía era la temporal que le entregaron, ya la cambió: no hay que volver a
            // pedírselo la próxima vez que ingrese con contraseña.
            if (usuario.DebeCambiarContrasena)
            {
                usuario.DebeCambiarContrasena = false;
                await _userManager.UpdateAsync(usuario);
            }

            // Cambiar la contraseña invalida las sesiones; esta se renueva para no echar a quien la cambió.
            await _signInManager.RefreshSignInAsync(usuario);

            Cambiada = true;
            return Page();
        }

        /// <summary>
        /// Determina quién está cambiando la contraseña. A mitad del ingreso solo se acepta a
        /// quien tiene pendiente el cambio obligatorio: quien está esperando el segundo factor
        /// todavía no demostró ser el dueño de la cuenta y no puede cambiar nada.
        /// </summary>
        private async Task<Usuario?> ResolverUsuarioAsync()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                EsObligatorio = false;
                return await _userManager.GetUserAsync(User);
            }

            var pendiente = await _signInManager.GetTwoFactorAuthenticationUserAsync();
            // Solo vale si el ingreso empezó con la contraseña temporal. Quien entró con Microsoft
            // y espera el segundo factor no puede fijar una contraseña sin conocer la anterior.
            if (pendiente is null || !await SegundoFactorPendiente.FaltaCambiarContrasenaAsync(HttpContext, pendiente))
                return null;

            EsObligatorio = true;
            return pendiente;
        }

        private IActionResult AlIngreso() => RedirectToPage("/Cuenta/Ingresar", new { returnUrl = ReturnUrl });

        public class DatosDeCambio
        {
            [DataType(DataType.Password)]
            public string? Actual { get; set; }

            [Required(ErrorMessage = "Ingresá la contraseña nueva.")]
            [DataType(DataType.Password)]
            public string Nueva { get; set; } = string.Empty;

            [Required(ErrorMessage = "Repetí la contraseña nueva.")]
            [Compare(nameof(Nueva), ErrorMessage = "Las dos contraseñas no coinciden.")]
            [DataType(DataType.Password)]
            public string Repetida { get; set; } = string.Empty;
        }
    }
}
