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
    /// Punto de retorno del ingreso con Microsoft: toma la identidad que Entra ID dejó en la
    /// cookie externa, busca a qué cuenta del sistema corresponde e inicia la sesión de esa cuenta.
    /// </summary>
    [AllowAnonymous]
    public class RetornoMicrosoftModel : PageModel
    {
        private readonly ICuentaService _cuentas;
        private readonly FlujoDeIngreso _flujo;

        public RetornoMicrosoftModel(ICuentaService cuentas, FlujoDeIngreso flujo)
        {
            _cuentas = cuentas;
            _flujo = flujo;
        }

        public async Task<IActionResult> OnGetAsync(string? returnUrl = null)
        {
            var externo = await HttpContext.AuthenticateAsync(IdentityConstants.ExternalScheme);

            if (!externo.Succeeded || externo.Principal is null)
                return RedirectToPage("/Cuenta/Ingresar", new { error = ErroresDeIngreso.MicrosoftFallo });

            var resultado = await _cuentas.ResolverCuentaDeMicrosoftAsync(externo.Principal);

            // La cookie externa es de un solo uso: ya cumplió su función, haya salido bien o mal.
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

            if (!resultado.Exitoso)
                return RedirectToPage("/Cuenta/Ingresar", new { error = resultado.CodigoDeError });

            // Microsoft cuenta como segundo factor solo si informa que lo hubo (claim amr = mfa).
            // Si la cuenta es administrativa y Microsoft la dejó pasar con un solo factor, el
            // segundo lo pone la app de autenticación del sistema: lo resuelve FlujoDeIngreso.
            return await _flujo.ContinuarAsync(
                this, resultado.Usuario!, CuentaService.ProveedorMicrosoft,
                RutasDeRetorno.Normalizar(returnUrl, Request),
                segundoFactorExterno: SegundoFactorPendiente.MicrosoftHizoMfa(externo.Principal));
        }
    }
}
