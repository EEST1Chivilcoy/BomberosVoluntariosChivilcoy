using System.Security.Claims;
using System.Security.Cryptography;
using FireForce.Client.Services;
using FireForce.Data;
using FireForce.Data.Models.Personas.Personal;
using FireForce.Data.Models.Usuarios;
using FireForce.Shared.Extensions;
using FireForce.Shared.Seguridad;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FireForce.Core.Services.Cuentas
{
    /// <inheritdoc cref="IGestionDeCuentas"/>
    /// <remarks>
    /// Cada operación abre su propio scope de servicios (y con él su propio DbContext y
    /// UserManager). Este servicio se usa desde componentes Blazor, donde el contexto del circuito
    /// se comparte y no admite operaciones simultáneas.
    /// </remarks>
    public class GestionDeCuentas : IGestionDeCuentas
    {
        // Sin caracteres que se confunden al dictarlos o copiarlos a mano (0/o, 1/l/i).
        private const string AlfabetoDeContrasenaTemporal = "abcdefghjkmnpqrstuvwxyz23456789";

        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<GestionDeCuentas> _logger;

        public GestionDeCuentas(IServiceScopeFactory scopes, ILogger<GestionDeCuentas> logger)
        {
            _scopes = scopes;
            _logger = logger;
        }

        public async Task<IReadOnlyList<CuentaResumen>> ListarAsync()
        {
            await using var scope = _scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<BomberosDbContext>();

            var usuarios = await db.Users.AsNoTracking().OrderBy(u => u.NombreParaMostrar).ToListAsync();

            var roles = await (from ur in db.UserRoles
                               join r in db.Roles on ur.RoleId equals r.Id
                               select new { ur.UserId, r.Name }).ToListAsync();

            var conMicrosoft = (await db.UserLogins.Select(l => l.UserId).Distinct().ToListAsync()).ToHashSet();

            var fichas = await db.Set<Personal>().AsNoTracking()
                .Where(p => p.UsuarioId != null)
                .Select(p => new { p.PersonaId, UsuarioId = p.UsuarioId!.Value, p.Tipo })
                .ToListAsync();

            var encargados = (await db.Dependencias.Select(d => d.EncargadoPersonaId).ToListAsync())
                .Concat(await db.VehiculoSalidas.Where(v => v.EncargadoId != null).Select(v => v.EncargadoId!.Value).ToListAsync())
                .ToHashSet();

            var ahora = DateTimeOffset.UtcNow;

            return usuarios.Select(u =>
            {
                var rolesDeLaCuenta = roles.Where(r => r.UserId == u.Id).Select(r => r.Name!).OrderBy(r => r).ToList();
                var fichasDeLaCuenta = fichas.Where(f => f.UsuarioId == u.Id).ToList();

                return new CuentaResumen(
                    u.Id,
                    u.UserName ?? string.Empty,
                    u.NombreParaMostrar,
                    fichasDeLaCuenta.Select(f => f.Tipo.GetDisplayName()).ToList(),
                    rolesDeLaCuenta,
                    TieneContrasena: u.PasswordHash != null,
                    u.DebeCambiarContrasena,
                    TieneSegundoFactor: u.TwoFactorEnabled,
                    Bloqueada: u.LockoutEnd != null && u.LockoutEnd > ahora,
                    EnlazadaConMicrosoft: conMicrosoft.Contains(u.Id),
                    EsAdministrativa: rolesDeLaCuenta.Any(r => RolesDeCuenta.Administrativos.Contains(r))
                        || fichasDeLaCuenta.Any(f => encargados.Contains(f.PersonaId)));
            }).ToList();
        }

        public Task<ResultadoDeCuenta> RestablecerContrasenaAsync(ClaimsPrincipal actor, int usuarioId) =>
            SobreLaCuentaAsync(actor, usuarioId, async (userManager, usuario) =>
            {
                var temporal = GenerarContrasenaTemporal();
                var token = await userManager.GeneratePasswordResetTokenAsync(usuario);
                var resultado = await userManager.ResetPasswordAsync(usuario, token, temporal);

                if (!resultado.Succeeded)
                    return ResultadoDeCuenta.Fallo(Errores(resultado));

                usuario.DebeCambiarContrasena = true;
                await userManager.UpdateAsync(usuario);
                await userManager.SetLockoutEndDateAsync(usuario, null);
                await userManager.ResetAccessFailedCountAsync(usuario);

                _logger.LogInformation("La cuenta {Actor} restableció la contraseña de la cuenta {UsuarioId}.", IdDe(actor), usuarioId);
                return ResultadoDeCuenta.Ok(temporal);
            });

        public Task<ResultadoDeCuenta> RestablecerSegundoFactorAsync(ClaimsPrincipal actor, int usuarioId) =>
            SobreLaCuentaAsync(actor, usuarioId, async (userManager, usuario) =>
            {
                await userManager.SetTwoFactorEnabledAsync(usuario, false);
                await userManager.ResetAuthenticatorKeyAsync(usuario);
                await userManager.GenerateNewTwoFactorRecoveryCodesAsync(usuario, 0);

                // Cierra las sesiones abiertas y olvida los dispositivos recordados.
                await userManager.UpdateSecurityStampAsync(usuario);

                _logger.LogInformation("La cuenta {Actor} restableció el segundo factor de la cuenta {UsuarioId}.", IdDe(actor), usuarioId);
                return ResultadoDeCuenta.Ok();
            });

        public Task<ResultadoDeCuenta> DesbloquearAsync(ClaimsPrincipal actor, int usuarioId) =>
            SobreLaCuentaAsync(actor, usuarioId, async (userManager, usuario) =>
            {
                await userManager.SetLockoutEndDateAsync(usuario, null);
                await userManager.ResetAccessFailedCountAsync(usuario);
                return ResultadoDeCuenta.Ok();
            });

        public async Task<ResultadoDeCuenta> CambiarRolesAsync(ClaimsPrincipal actor, int usuarioId, IReadOnlyCollection<string> roles)
        {
            if (!actor.IsInRole(RolesDeCuenta.Administrador))
                return ResultadoDeCuenta.Fallo("Solo un administrador puede asignar roles.");

            var pedidos = roles.Select(r => r.ToLowerInvariant()).Distinct().ToList();
            if (pedidos.Any(r => !RolesDeCuenta.Administrativos.Contains(r)))
                return ResultadoDeCuenta.Fallo("Alguno de los roles no existe.");

            // Nadie se quita a sí mismo el rol de administrador: evita quedarse sin ninguno por error.
            if (IdDe(actor) == usuarioId.ToString() && !pedidos.Contains(RolesDeCuenta.Administrador))
                return ResultadoDeCuenta.Fallo("No podés quitarte a vos mismo el rol de administrador.");

            await using var scope = _scopes.CreateAsyncScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<int>>>();

            var usuario = await userManager.FindByIdAsync(usuarioId.ToString());
            if (usuario is null)
                return ResultadoDeCuenta.Fallo("La cuenta no existe.");

            var actuales = await userManager.GetRolesAsync(usuario);

            foreach (var rol in pedidos.Except(actuales, StringComparer.OrdinalIgnoreCase))
            {
                if (!await roleManager.RoleExistsAsync(rol))
                    await roleManager.CreateAsync(new IdentityRole<int>(rol));

                await userManager.AddToRoleAsync(usuario, rol);
            }

            var aQuitar = actuales.Except(pedidos, StringComparer.OrdinalIgnoreCase).ToList();
            if (aQuitar.Count > 0)
                await userManager.RemoveFromRolesAsync(usuario, aQuitar);

            // Los roles viajan en la sesión: se cierra para que el cambio valga desde el próximo ingreso.
            await userManager.UpdateSecurityStampAsync(usuario);

            _logger.LogInformation("La cuenta {Actor} dejó a la cuenta {UsuarioId} con los roles [{Roles}].",
                IdDe(actor), usuarioId, string.Join(", ", pedidos));
            return ResultadoDeCuenta.Ok();
        }

        public async Task CrearCuentasFaltantesAsync()
        {
            await using var scope = _scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<ICuentaService>().SincronizarCuentasConFichasAsync();
        }

        /// <summary>
        /// Ejecuta una operación sobre una cuenta después de validar que quien la pide puede
        /// hacerlo: tiene que ser secretaría o administrador, y solo un administrador puede tocar
        /// una cuenta que tiene roles.
        /// </summary>
        private async Task<ResultadoDeCuenta> SobreLaCuentaAsync(
            ClaimsPrincipal actor, int usuarioId, Func<UserManager<Usuario>, Usuario, Task<ResultadoDeCuenta>> operacion)
        {
            var esAdministrador = actor.IsInRole(RolesDeCuenta.Administrador);

            if (!esAdministrador && !actor.IsInRole(RolesDeCuenta.Secretaria))
                return ResultadoDeCuenta.Fallo("No tenés permiso para administrar cuentas.");

            await using var scope = _scopes.CreateAsyncScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Usuario>>();

            var usuario = await userManager.FindByIdAsync(usuarioId.ToString());
            if (usuario is null)
                return ResultadoDeCuenta.Fallo("La cuenta no existe.");

            if (!esAdministrador && (await userManager.GetRolesAsync(usuario)).Count > 0)
                return ResultadoDeCuenta.Fallo("Solo un administrador puede modificar una cuenta que tiene roles.");

            return await operacion(userManager, usuario);
        }

        /// <summary>Genera una contraseña del estilo <c>k7mq-x2hp-9wtn</c>: fácil de dictar y de tipear.</summary>
        private static string GenerarContrasenaTemporal()
        {
            var grupos = Enumerable.Range(0, 3).Select(_ =>
                new string(Enumerable.Range(0, 4)
                    .Select(_ => AlfabetoDeContrasenaTemporal[RandomNumberGenerator.GetInt32(AlfabetoDeContrasenaTemporal.Length)])
                    .ToArray()));

            return string.Join('-', grupos);
        }

        private static string? IdDe(ClaimsPrincipal actor) => actor.FindFirstValue(ClaimTypes.NameIdentifier);

        private static string Errores(IdentityResult resultado) =>
            string.Join(" ", resultado.Errors.Select(e => e.Description));
    }
}
