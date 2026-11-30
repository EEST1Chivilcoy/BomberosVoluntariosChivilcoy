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
                // El ingreso con contraseña pide el DNI. Una cuenta sin ficha creada por Microsoft
                // tiene el correo como usuario: una contraseña no le serviría para nada.
                if (string.IsNullOrEmpty(usuario.UserName) || !usuario.UserName.All(char.IsDigit))
                {
                    return ResultadoDeCuenta.Fallo(
                        "Esta cuenta no tiene un documento con el que ingresar: solo puede entrar con Microsoft.");
                }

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
            var pedidos = roles.Select(r => r.ToLowerInvariant()).Distinct().ToList();
            if (pedidos.Any(r => !RolesDeCuenta.Administrativos.Contains(r)))
                return ResultadoDeCuenta.Fallo("Alguno de los roles no existe.");

            // Nadie se quita a sí mismo el rol de administrador: evita quedarse sin ninguno por error.
            if (IdDe(actor) == usuarioId.ToString() && !pedidos.Contains(RolesDeCuenta.Administrador))
                return ResultadoDeCuenta.Fallo("No podés quitarte a vos mismo el rol de administrador.");

            await using var scope = _scopes.CreateAsyncScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<int>>>();

            var rolesDelActor = await RolesVigentesAsync(userManager, actor);
            if (!rolesDelActor.Contains(RolesDeCuenta.Administrador, StringComparer.OrdinalIgnoreCase))
                return ResultadoDeCuenta.Fallo("Solo un administrador puede asignar roles.");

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

        public async Task<ResultadoDeCuenta> ActualizarCuentaDeFichaAsync(int personaId)
        {
            await using var scope = _scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<BomberosDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Usuario>>();

            var ficha = await db.Set<Personal>().AsNoTracking().FirstOrDefaultAsync(p => p.PersonaId == personaId);
            if (ficha?.UsuarioId is null)
                return ResultadoDeCuenta.Ok();

            var usuario = await userManager.FindByIdAsync(ficha.UsuarioId.Value.ToString());
            if (usuario is null)
                return ResultadoDeCuenta.Ok();

            usuario.NombreParaMostrar = $"{ficha.Nombre} {ficha.Apellido}".Trim();
            await userManager.UpdateAsync(usuario);

            // El nombre de usuario es el DNI: si se corrigió en la ficha, la cuenta lo sigue.
            var documento = ficha.Documento.ToString();
            if (usuario.UserName == documento)
                return ResultadoDeCuenta.Ok();

            // Ese DNI ya es el usuario de otra cuenta, o sea, de otra persona. No se mezclan.
            if (await userManager.FindByNameAsync(documento) is not null)
            {
                _logger.LogWarning("La ficha {PersonaId} cambió de documento pero su cuenta {UsuarioId} no se pudo renombrar: el documento ya es de otra cuenta.", personaId, usuario.Id);
                return ResultadoDeCuenta.Fallo(
                    "La ficha se guardó, pero el documento nuevo ya pertenece a otra cuenta. " +
                    "Esta persona sigue ingresando con su documento anterior: revisá cuál de las dos fichas está mal.");
            }

            // Una cuenta es una persona, y una persona tiene un solo DNI: la corrección se lleva a
            // sus otras fichas (el ex bombero que integra la comisión tiene dos). Si no, quedarían
            // con el documento viejo y la cuenta no sabría con cuál ingresar.
            var otrasFichas = await db.Set<Personal>()
                .Where(p => p.UsuarioId == usuario.Id && p.PersonaId != personaId && p.Documento != ficha.Documento)
                .ToListAsync();

            foreach (var otra in otrasFichas)
            {
                // Dentro de un mismo tipo de personal el documento no se repite.
                var ocupado = await db.Set<Personal>().AnyAsync(p =>
                    p.Tipo == otra.Tipo && p.Documento == ficha.Documento && p.PersonaId != otra.PersonaId);

                if (ocupado)
                {
                    return ResultadoDeCuenta.Fallo(
                        "La ficha se guardó, pero esta persona tiene otra ficha que no se pudo corregir porque el documento " +
                        "nuevo ya lo usa alguien más. Sigue ingresando con su documento anterior.");
                }

                otra.Documento = ficha.Documento;
            }

            if (otrasFichas.Count > 0)
                await db.SaveChangesAsync();

            var renombrado = await userManager.SetUserNameAsync(usuario, documento);
            if (!renombrado.Succeeded)
                return ResultadoDeCuenta.Fallo("La ficha se guardó, pero no se pudo actualizar el usuario de ingreso: " + Errores(renombrado));

            _logger.LogInformation("La cuenta {UsuarioId} pasó a ingresar con el documento corregido; se actualizaron {Cantidad} fichas más.", usuario.Id, otrasFichas.Count);
            return ResultadoDeCuenta.Ok();
        }

        /// <summary>
        /// Ejecuta una operación sobre una cuenta después de validar que quien la pide puede
        /// hacerlo: tiene que ser secretaría o administrador, y solo un administrador puede tocar
        /// una cuenta que tiene roles.
        /// </summary>
        /// <remarks>
        /// Los permisos de quien pide se leen de la base en cada operación
        /// (<see cref="RolesVigentesAsync"/>), no de su sesión.
        /// </remarks>
        private async Task<ResultadoDeCuenta> SobreLaCuentaAsync(
            ClaimsPrincipal actor, int usuarioId, Func<UserManager<Usuario>, Usuario, Task<ResultadoDeCuenta>> operacion)
        {
            await using var scope = _scopes.CreateAsyncScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Usuario>>();

            var rolesDelActor = await RolesVigentesAsync(userManager, actor);
            var esAdministrador = rolesDelActor.Contains(RolesDeCuenta.Administrador, StringComparer.OrdinalIgnoreCase);

            if (!esAdministrador && !rolesDelActor.Contains(RolesDeCuenta.Secretaria, StringComparer.OrdinalIgnoreCase))
                return ResultadoDeCuenta.Fallo("No tenés permiso para administrar cuentas.");

            var usuario = await userManager.FindByIdAsync(usuarioId.ToString());
            if (usuario is null)
                return ResultadoDeCuenta.Fallo("La cuenta no existe.");

            if (!esAdministrador && (await userManager.GetRolesAsync(usuario)).Count > 0)
                return ResultadoDeCuenta.Fallo("Solo un administrador puede modificar una cuenta que tiene roles.");

            return await operacion(userManager, usuario);
        }

        /// <summary>
        /// Roles que quien pide la operación tiene <b>ahora</b>, leídos de la base.
        /// </summary>
        /// <remarks>
        /// No se usan los roles de la sesión: en Blazor Server la pantalla conserva la identidad
        /// con la que se abrió, así que a quien le quitaron el rol lo seguiría teniendo en una
        /// pestaña abierta, y podría hasta devolvérselo. Se valida acá, donde se administran las
        /// cuentas, en lugar de revalidar la sesión en cada consulta del sistema.
        /// </remarks>
        private static async Task<IList<string>> RolesVigentesAsync(UserManager<Usuario> userManager, ClaimsPrincipal actor)
        {
            var id = IdDe(actor);
            var cuenta = id is null ? null : await userManager.FindByIdAsync(id);

            return cuenta is null ? Array.Empty<string>() : await userManager.GetRolesAsync(cuenta);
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
