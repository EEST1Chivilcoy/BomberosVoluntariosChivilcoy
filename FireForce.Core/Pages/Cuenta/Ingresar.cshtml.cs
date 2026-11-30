using System.ComponentModel.DataAnnotations;
using FireForce.Core.Services.Cuentas;
using FireForce.Data.Models.Usuarios;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FireForce.Core.Pages.Cuenta
{
    /// <summary>
    /// Pantalla de ingreso con las dos puertas: DNI y contraseña, o cuenta de Microsoft.
    /// </summary>
    /// <remarks>
    /// Es una Razor Page y no un componente Blazor a propósito: iniciar sesión escribe una cookie,
    /// y eso solo se puede hacer en una petición HTTP, no dentro de un circuito de Blazor Server.
    /// </remarks>
    [AllowAnonymous]
    public class IngresarModel : PageModel
    {
        private readonly SignInManager<Usuario> _signInManager;
        private readonly UserManager<Usuario> _userManager;
        private readonly ICuentaService _cuentas;
        private readonly IConfiguration _configuration;
        private readonly ILogger<IngresarModel> _logger;

        public IngresarModel(
            SignInManager<Usuario> signInManager,
            UserManager<Usuario> userManager,
            ICuentaService cuentas,
            IConfiguration configuration,
            ILogger<IngresarModel> logger)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _cuentas = cuentas;
            _configuration = configuration;
            _logger = logger;
        }

        [BindProperty]
        public DatosDeIngreso Datos { get; set; } = new();

        /// <summary>Ruta local a la que se vuelve después de ingresar.</summary>
        public string ReturnUrl { get; private set; } = RutasDeRetorno.PorDefecto;

        /// <summary>Mensaje de error para mostrar arriba del formulario.</summary>
        public string? Error { get; private set; }

        /// <summary>
        /// La puerta de DNI y contraseña se habilita por configuración
        /// (<c>Login:ContrasenaHabilitada</c>), para poder desplegar sin abrirla.
        /// </summary>
        public bool ContrasenaHabilitada => _configuration.GetValue<bool>("Login:ContrasenaHabilitada");

        public IActionResult OnGet(string? returnUrl = null, string? error = null)
        {
            ReturnUrl = RutasDeRetorno.Normalizar(returnUrl, Request);

            if (User.Identity?.IsAuthenticated == true)
                return LocalRedirect(ReturnUrl);

            Error = ErroresDeIngreso.Mensaje(error);
            return Page();
        }

        /// <summary>Puerta 1: DNI y contraseña.</summary>
        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            ReturnUrl = RutasDeRetorno.Normalizar(returnUrl, Request);

            if (!ContrasenaHabilitada)
                return NotFound();

            if (!ModelState.IsValid)
                return Page();

            // Se acepta el DNI con puntos o espacios: "30.123.456" es lo mismo que "30123456".
            var documento = new string(Datos.Documento.Where(char.IsDigit).ToArray());
            var usuario = await _userManager.FindByNameAsync(documento);

            // El mismo mensaje para "no existe" y "contraseña incorrecta": no se confirma qué DNI
            // tiene cuenta.
            const string credencialesInvalidas = "El documento o la contraseña no son correctos.";

            if (usuario is null)
            {
                Error = credencialesInvalidas;
                return Page();
            }

            var resultado = await _signInManager.CheckPasswordSignInAsync(usuario, Datos.Contrasena, lockoutOnFailure: true);

            if (resultado.IsLockedOut)
            {
                _logger.LogWarning("Cuenta {UsuarioId} bloqueada por intentos fallidos.", usuario.Id);
                Error = "La cuenta quedó bloqueada por varios intentos fallidos. Probá de nuevo en 15 minutos.";
                return Page();
            }

            if (!resultado.Succeeded)
            {
                Error = credencialesInvalidas;
                return Page();
            }

            // Las cuentas administrativas necesitan un segundo factor: el código de la app de
            // autenticación. Esto se evalúa después de validar la contraseña, para no revelar qué
            // DNI es administrativo. Quien ya configuró la app la sigue usando aunque deje de ser
            // administrativo.
            var necesitaSegundoFactor = usuario.TwoFactorEnabled || await _cuentas.EsAdministrativoAsync(usuario);
            var dispositivoRecordado = usuario.TwoFactorEnabled && await _signInManager.IsTwoFactorClientRememberedAsync(usuario);

            if (necesitaSegundoFactor && !dispositivoRecordado)
            {
                await SegundoFactorPendiente.GuardarAsync(HttpContext, usuario, proveedor: null);

                return RedirectToPage(
                    usuario.TwoFactorEnabled ? "/Cuenta/SegundoFactor" : "/Cuenta/ConfigurarSegundoFactor",
                    new { returnUrl = ReturnUrl });
            }

            await _signInManager.SignInWithClaimsAsync(
                usuario, isPersistent: false,
                SegundoFactorPendiente.ClaimsDeSesion(proveedor: null, conSegundoFactor: dispositivoRecordado));

            return LocalRedirect(ReturnUrl);
        }

        /// <summary>Puerta 2: cuenta de Microsoft (Entra ID).</summary>
        public IActionResult OnPostMicrosoft(string? returnUrl = null)
        {
            var retorno = Url.Page("/Cuenta/RetornoMicrosoft", new { returnUrl = RutasDeRetorno.Normalizar(returnUrl, Request) });
            var propiedades = _signInManager.ConfigureExternalAuthenticationProperties(
                OpenIdConnectDefaults.AuthenticationScheme, retorno);

            return Challenge(propiedades, OpenIdConnectDefaults.AuthenticationScheme);
        }

        public class DatosDeIngreso
        {
            [Required(ErrorMessage = "Ingresá tu número de documento.")]
            [RegularExpression(@"^[\d.\s]{7,12}$", ErrorMessage = "El documento solo lleva números.")]
            public string Documento { get; set; } = string.Empty;

            [Required(ErrorMessage = "Ingresá tu contraseña.")]
            [DataType(DataType.Password)]
            public string Contrasena { get; set; } = string.Empty;
        }
    }

    /// <summary>
    /// Valida la ruta a la que se vuelve después de ingresar, para que un enlace armado por un
    /// tercero no pueda mandar al usuario a otro sitio.
    /// </summary>
    public static class RutasDeRetorno
    {
        public const string PorDefecto = "/fire-force/";

        private static readonly string[] PaginasPublicas = { "/", "/contacto", "/cuerpo-activo", "/historia" };

        public static string Normalizar(string? returnUrl, HttpRequest request)
        {
            if (string.IsNullOrWhiteSpace(returnUrl))
                return PorDefecto;

            // Blazor manda la URL absoluta de la página pedida: solo sirve si es de este mismo sitio.
            if (Uri.TryCreate(returnUrl, UriKind.Absolute, out var absoluta))
            {
                var mismoSitio = string.Equals(absoluta.Host, request.Host.Host, StringComparison.OrdinalIgnoreCase)
                    && (absoluta.Scheme == Uri.UriSchemeHttp || absoluta.Scheme == Uri.UriSchemeHttps);

                if (!mismoSitio)
                    return PorDefecto;

                returnUrl = absoluta.PathAndQuery;
            }

            // Tiene que ser una ruta local: "/algo", nunca "//otro-sitio" ni "/\otro-sitio".
            if (!returnUrl.StartsWith('/') || returnUrl.StartsWith("//") || returnUrl.StartsWith("/\\"))
                return PorDefecto;

            var ruta = returnUrl.Split('?', '#')[0];

            // Después de ingresar no tiene sentido volver a la cara pública ni a la propia cuenta.
            if (PaginasPublicas.Contains(ruta, StringComparer.OrdinalIgnoreCase)
                || ruta.StartsWith("/cuenta/", StringComparison.OrdinalIgnoreCase))
                return PorDefecto;

            return returnUrl;
        }
    }
}
