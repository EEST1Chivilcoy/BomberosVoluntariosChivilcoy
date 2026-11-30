using System.Security.Claims;
using FireForce.Data.Models.Usuarios;
using FireForce.Shared.Seguridad;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace FireForce.Core.Services.Cuentas
{
    /// <summary>
    /// Agrega a la sesión los claims propios del sistema: el nombre para mostrar y la marca de
    /// cuenta administrativa. Se calculan al iniciar sesión.
    /// </summary>
    public class FabricaDeClaimsDeUsuario : UserClaimsPrincipalFactory<Usuario, IdentityRole<int>>
    {
        private readonly ICuentaService _cuentas;

        public FabricaDeClaimsDeUsuario(
            UserManager<Usuario> userManager,
            RoleManager<IdentityRole<int>> roleManager,
            IOptions<IdentityOptions> options,
            ICuentaService cuentas)
            : base(userManager, roleManager, options)
        {
            _cuentas = cuentas;
        }

        protected override async Task<ClaimsIdentity> GenerateClaimsAsync(Usuario user)
        {
            var identidad = await base.GenerateClaimsAsync(user);

            var nombre = string.IsNullOrWhiteSpace(user.NombreParaMostrar) ? "Usuario" : user.NombreParaMostrar;
            identidad.AddClaim(new Claim(ClaimsDeCuenta.NombreParaMostrar, nombre));

            if (await _cuentas.EsAdministrativoAsync(user))
                identidad.AddClaim(new Claim(ClaimsDeCuenta.Administrativo, "true"));

            return identidad;
        }
    }
}
