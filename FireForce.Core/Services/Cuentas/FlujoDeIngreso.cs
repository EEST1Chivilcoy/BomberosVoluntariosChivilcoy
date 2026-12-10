using FireForce.Data.Models.Usuarios;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FireForce.Core.Services.Cuentas
{
    /// <summary>
    /// Decide qué sigue después de que una persona pasó el primer factor (contraseña o Microsoft):
    /// cambiar la contraseña temporal, pasar el segundo factor o iniciar la sesión.
    /// </summary>
    /// <remarks>
    /// Está en un solo lugar porque lo usan las dos puertas y las páginas intermedias, y el orden
    /// importa: primero la contraseña temporal, después el segundo factor, recién al final la sesión.
    /// </remarks>
    public class FlujoDeIngreso
    {
        private readonly SignInManager<Usuario> _signInManager;
        private readonly ICuentaService _cuentas;
        private readonly bool _omitirSegundoFactor;

        public FlujoDeIngreso(
            SignInManager<Usuario> signInManager, ICuentaService cuentas,
            IConfiguration configuration, IWebHostEnvironment entorno)
        {
            _signInManager = signInManager;
            _cuentas = cuentas;

            // Solo para desarrollo: permite entrar como administrativo sin tener un celular con la
            // app configurada para cada base local. Doble llave, entorno Development y la clave
            // Login:OmitirSegundoFactor, para que una variable mal cargada en producción no lo
            // active. La clave vive en appsettings.Development.json, que el proyecto excluye de
            // la publicación: en producción ese archivo no existe.
            // La contraseña se pide siempre: esto no saltea el ingreso.
            _omitirSegundoFactor = entorno.IsDevelopment()
                && configuration.GetValue<bool>("Login:OmitirSegundoFactor");
        }

        /// <param name="proveedor"><c>null</c> si entró con contraseña, o el nombre del proveedor externo.</param>
        /// <param name="segundoFactorExterno">El proveedor externo informó que ya hubo un segundo factor.</param>
        public async Task<IActionResult> ContinuarAsync(
            PageModel pagina, Usuario usuario, string? proveedor, string returnUrl, bool segundoFactorExterno = false)
        {
            var http = pagina.HttpContext;

            // 0. Un usuario deshabilitado no entra por ninguna puerta. El bloqueo por intentos
            //    fallidos, en cambio, solo cierra la puerta de la contraseña: quien entra con
            //    Microsoft no la usó, y si la cerrara cualquiera que conozca un documento podría
            //    dejar afuera a esa persona tipeando contraseñas al azar.
            var bloqueado = proveedor is null
                ? await _signInManager.UserManager.IsLockedOutAsync(usuario)
                : usuario.EstaDeshabilitado;

            if (bloqueado)
            {
                await http.SignOutAsync(IdentityConstants.TwoFactorUserIdScheme);
                return pagina.RedirectToPage("/Cuenta/Ingresar", new { error = ErroresDeIngreso.UsuarioBloqueado });
            }

            // 1. Contraseña temporal entregada por secretaría: hay que cambiarla antes de seguir.
            //    No aplica a quien entra con Microsoft, que no usó esa contraseña.
            if (proveedor is null && usuario.DebeCambiarContrasena)
            {
                await SegundoFactorPendiente.GuardarAsync(http, usuario, proveedor);
                return pagina.RedirectToPage("/Cuenta/CambiarContrasena", new { returnUrl });
            }

            // 2. Segundo factor. Con contraseña lo necesita toda cuenta administrativa, y también
            //    quien ya configuró la app aunque haya dejado de serlo. Con Microsoft, solo la
            //    administrativa a la que Microsoft dejó pasar con un único factor.
            var conSegundoFactor = segundoFactorExterno;

            if (!conSegundoFactor && !_omitirSegundoFactor)
            {
                var loNecesita = (proveedor is null && usuario.TwoFactorEnabled)
                    || await _cuentas.EsAdministrativoAsync(usuario);

                if (loNecesita)
                {
                    var dispositivoRecordado = usuario.TwoFactorEnabled
                        && await _signInManager.IsTwoFactorClientRememberedAsync(usuario);

                    if (!dispositivoRecordado)
                    {
                        await SegundoFactorPendiente.GuardarAsync(http, usuario, proveedor);

                        return pagina.RedirectToPage(
                            usuario.TwoFactorEnabled ? "/Cuenta/SegundoFactor" : "/Cuenta/ConfigurarSegundoFactor",
                            new { returnUrl });
                    }

                    conSegundoFactor = true;
                }
            }

            // 3. Sesión.
            await http.SignOutAsync(IdentityConstants.TwoFactorUserIdScheme);
            await _signInManager.SignInWithClaimsAsync(
                usuario, isPersistent: false, SegundoFactorPendiente.ClaimsDeSesion(proveedor, conSegundoFactor));

            return pagina.LocalRedirect(returnUrl);
        }
    }
}
