using System.ComponentModel.DataAnnotations;
using FireForce.Core.Services.Cuentas;
using FireForce.Data.Models.Usuarios;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QRCoder;

namespace FireForce.Core.Pages.Cuenta
{
    /// <summary>
    /// Primera configuración de la app de autenticación de una cuenta administrativa. Se llega
    /// acá a mitad del ingreso, cuando la cuenta necesita un segundo factor y todavía no lo tiene.
    /// </summary>
    [AllowAnonymous]
    public class ConfigurarSegundoFactorModel : PageModel
    {
        /// <summary>Nombre con el que la cuenta aparece en la app de autenticación.</summary>
        private const string Emisor = "Bomberos Chivilcoy";

        private const int CantidadDeCodigosDeRecuperacion = 8;

        private readonly SignInManager<Usuario> _signInManager;
        private readonly UserManager<Usuario> _userManager;

        public ConfigurarSegundoFactorModel(SignInManager<Usuario> signInManager, UserManager<Usuario> userManager)
        {
            _signInManager = signInManager;
            _userManager = userManager;
        }

        [BindProperty]
        public DatosDeConfiguracion Datos { get; set; } = new();

        public string ReturnUrl { get; private set; } = RutasDeRetorno.PorDefecto;

        public string? Error { get; private set; }

        /// <summary>Clave para cargar a mano en la app, en grupos de 4 caracteres.</summary>
        public string ClaveParaMostrar { get; private set; } = string.Empty;

        /// <summary>Imagen del código QR, como data URI.</summary>
        public string QrComoDataUri { get; private set; } = string.Empty;

        /// <summary>
        /// Códigos de recuperación recién generados. Solo tiene valor justo después de terminar
        /// la configuración: se muestran una única vez.
        /// </summary>
        public IReadOnlyList<string>? CodigosDeRecuperacion { get; private set; }

        public async Task<IActionResult> OnGetAsync(string? returnUrl = null)
        {
            ReturnUrl = RutasDeRetorno.Normalizar(returnUrl, Request);

            var usuario = await _signInManager.GetTwoFactorAuthenticationUserAsync();
            if (usuario is null)
                return RedirectToPage("/Cuenta/Ingresar", new { returnUrl = ReturnUrl });

            // El cambio de la contraseña temporal va antes que este paso.
            if (await SegundoFactorPendiente.FaltaCambiarContrasenaAsync(HttpContext, usuario))
                return RedirectToPage("/Cuenta/CambiarContrasena", new { returnUrl = ReturnUrl });

            // Quien ya lo tiene configurado no puede reemplazarlo desde acá con solo el primer
            // factor: tiene que pasar por el código.
            if (usuario.TwoFactorEnabled)
                return RedirectToPage("/Cuenta/SegundoFactor", new { returnUrl = ReturnUrl });

            await CargarClaveAsync(usuario);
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

            if (usuario.TwoFactorEnabled)
                return RedirectToPage("/Cuenta/SegundoFactor", new { returnUrl = ReturnUrl });

            // Lo pudieron deshabilitar mientras tenía esta pantalla abierta.
            if (usuario.EstaDeshabilitado)
            {
                await HttpContext.SignOutAsync(IdentityConstants.TwoFactorUserIdScheme);
                return RedirectToPage("/Cuenta/Ingresar", new { error = ErroresDeIngreso.UsuarioBloqueado });
            }

            if (!ModelState.IsValid)
            {
                await CargarClaveAsync(usuario);
                return Page();
            }

            var codigo = Datos.Codigo.Replace(" ", string.Empty).Replace("-", string.Empty);
            var valido = await _userManager.VerifyTwoFactorTokenAsync(
                usuario, _userManager.Options.Tokens.AuthenticatorTokenProvider, codigo);

            if (!valido)
            {
                Error = "El código no es correcto. Revisá que la hora del celular esté bien y probá con el código siguiente.";
                await CargarClaveAsync(usuario);
                return Page();
            }

            var proveedor = await SegundoFactorPendiente.ProveedorAsync(HttpContext);

            await _userManager.SetTwoFactorEnabledAsync(usuario, true);
            var codigos = await _userManager.GenerateNewTwoFactorRecoveryCodesAsync(usuario, CantidadDeCodigosDeRecuperacion);

            await HttpContext.SignOutAsync(IdentityConstants.TwoFactorUserIdScheme);
            await _signInManager.SignInWithClaimsAsync(
                usuario, isPersistent: false,
                SegundoFactorPendiente.ClaimsDeSesion(proveedor, conSegundoFactor: true));

            // La sesión ya está iniciada; esta misma respuesta muestra los códigos por única vez.
            CodigosDeRecuperacion = codigos?.ToList() ?? new List<string>();
            return Page();
        }

        private async Task CargarClaveAsync(Usuario usuario)
        {
            var clave = await _userManager.GetAuthenticatorKeyAsync(usuario);
            if (string.IsNullOrEmpty(clave))
            {
                await _userManager.ResetAuthenticatorKeyAsync(usuario);
                clave = await _userManager.GetAuthenticatorKeyAsync(usuario) ?? string.Empty;
            }

            ClaveParaMostrar = string.Join(' ', clave.Chunk(4).Select(grupo => new string(grupo))).ToLowerInvariant();

            // La etiqueta lleva el nombre de la persona, no el DNI.
            var etiqueta = string.IsNullOrWhiteSpace(usuario.NombreParaMostrar) ? "Cuenta" : usuario.NombreParaMostrar;
            var uri = $"otpauth://totp/{Uri.EscapeDataString(Emisor)}:{Uri.EscapeDataString(etiqueta)}" +
                      $"?secret={clave}&issuer={Uri.EscapeDataString(Emisor)}&digits=6";

            using var generador = new QRCodeGenerator();
            using var datos = generador.CreateQrCode(uri, QRCodeGenerator.ECCLevel.M);
            var png = new PngByteQRCode(datos).GetGraphic(6);
            QrComoDataUri = "data:image/png;base64," + Convert.ToBase64String(png);
        }

        public class DatosDeConfiguracion
        {
            [Required(ErrorMessage = "Ingresá el código de 6 dígitos que muestra la app.")]
            [RegularExpression(@"^[\d\s-]{6,8}$", ErrorMessage = "El código tiene 6 dígitos.")]
            public string Codigo { get; set; } = string.Empty;
        }
    }
}
