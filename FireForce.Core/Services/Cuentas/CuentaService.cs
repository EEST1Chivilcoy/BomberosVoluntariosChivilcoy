using System.Security.Claims;
using FireForce.Data;
using FireForce.Data.Models.Personas.Personal;
using FireForce.Data.Models.Usuarios;
using FireForce.Shared.Seguridad;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Identity.Web;

namespace FireForce.Core.Services.Cuentas
{
    /// <inheritdoc cref="ICuentaService"/>
    /// <remarks>
    /// Usa el <see cref="BomberosDbContext"/> del scope, el mismo que el store de Identity. Solo se
    /// invoca desde peticiones HTTP y desde el arranque, nunca desde un circuito de Blazor, así que
    /// no hay operaciones concurrentes sobre el contexto.
    /// </remarks>
    public class CuentaService : ICuentaService
    {
        /// <summary>
        /// Nombre del proveedor con el que se guardan los enlaces a cuentas de Microsoft. La clave
        /// del enlace es el <c>oid</c> de Entra ID, que es inmutable; el correo no se usa como clave.
        /// </summary>
        public const string ProveedorMicrosoft = "Microsoft";

        private readonly UserManager<Usuario> _userManager;
        private readonly RoleManager<IdentityRole<int>> _roleManager;
        private readonly BomberosDbContext _db;
        private readonly string? _tenantId;
        private readonly ILogger<CuentaService> _logger;

        public CuentaService(
            UserManager<Usuario> userManager,
            RoleManager<IdentityRole<int>> roleManager,
            BomberosDbContext db,
            IConfiguration configuration,
            ILogger<CuentaService> logger)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _db = db;
            _tenantId = configuration["AzureAd:TenantId"];
            _logger = logger;
        }

        public async Task<bool> EsAdministrativoAsync(Usuario usuario)
        {
            var roles = await _userManager.GetRolesAsync(usuario);
            if (roles.Any(r => RolesDeCuenta.Administrativos.Contains(r, StringComparer.OrdinalIgnoreCase)))
                return true;

            var fichas = await _db.Set<Personal>()
                .Where(p => p.UsuarioId == usuario.Id)
                .Select(p => p.PersonaId)
                .ToListAsync();

            if (fichas.Count == 0)
                return false;

            // Encargado no es un rol que se asigna: sale de los datos. Así no hay dos lugares que
            // mantener sincronizados cuando cambia el encargado de una dependencia o de un móvil.
            return await _db.Dependencias.AnyAsync(d => fichas.Contains(d.EncargadoPersonaId))
                || await _db.VehiculoSalidas.AnyAsync(v => v.EncargadoId != null && fichas.Contains(v.EncargadoId.Value));
        }

        public async Task<ResultadoIngresoMicrosoft> ResolverCuentaDeMicrosoftAsync(ClaimsPrincipal identidadMicrosoft)
        {
            var oid = identidadMicrosoft.GetObjectId();
            var tenant = identidadMicrosoft.GetTenantId();

            if (string.IsNullOrEmpty(oid))
                return new(null, ErroresDeIngreso.MicrosoftFallo);

            // La app es de un solo tenant y el handler ya valida el emisor; esto es una segunda
            // barrera, porque más abajo se confía en el correo para el primer enlace.
            if (!string.Equals(tenant, _tenantId, StringComparison.OrdinalIgnoreCase))
                return new(null, ErroresDeIngreso.MicrosoftOtroTenant);

            var rolesDelToken = identidadMicrosoft.FindAll("roles")
                .Concat(identidadMicrosoft.FindAll(ClaimTypes.Role))
                .Select(c => c.Value.ToLowerInvariant())
                .Where(r => RolesDeCuenta.Administrativos.Contains(r))
                .Distinct()
                .ToList();

            var usuario = await _userManager.FindByLoginAsync(ProveedorMicrosoft, oid);

            if (usuario is null)
            {
                var correo = identidadMicrosoft.FindFirstValue("preferred_username")
                    ?? identidadMicrosoft.FindFirstValue(ClaimTypes.Upn)
                    ?? identidadMicrosoft.FindFirstValue(ClaimTypes.Email);

                var ficha = await BuscarFichaAsync(oid, correo);

                if (ficha is not null)
                {
                    usuario = await ObtenerOCrearCuentaDeFichaAsync(ficha);
                }
                else if (rolesDelToken.Count > 0 && !string.IsNullOrWhiteSpace(correo))
                {
                    // Cuenta sin ficha: quien administra el sistema sin ser personal del cuartel.
                    // Solo se crea si Entra ID ya le había dado un rol de la aplicación.
                    usuario = await CrearCuentaSinFichaAsync(correo, NombreDeMicrosoft(identidadMicrosoft));
                }

                if (usuario is null)
                {
                    _logger.LogWarning("Ingreso con Microsoft rechazado: la identidad {Oid} no corresponde a ninguna ficha.", oid);
                    return new(null, ErroresDeIngreso.MicrosoftSinCuenta);
                }

                // Se pregunta antes de enlazar: una persona puede tener más de una identidad de
                // Microsoft (dos fichas con el mismo DNI), y solo la primera trae roles.
                var yaTeniaMicrosoft = (await _userManager.GetLoginsAsync(usuario))
                    .Any(l => l.LoginProvider == ProveedorMicrosoft);

                await EnlazarMicrosoftAsync(usuario, oid);

                // Los roles de Entra ID se importan una sola vez por cuenta, en su primer enlace
                // con Microsoft. Es el puente para que quien ya administraba conserve su rol el
                // día del despliegue; desde ahí la única autoridad es la pantalla de Cuentas. Si
                // se reimportaran, quitar un rol en la app no duraría.
                if (!yaTeniaMicrosoft)
                    await ImportarRolesAsync(usuario, rolesDelToken);
            }

            // Una cuenta sin ficha que quedó con el correo como nombre toma el nombre real apenas
            // Microsoft lo informa.
            var nombre = NombreDeMicrosoft(identidadMicrosoft);
            if (!string.IsNullOrWhiteSpace(nombre) && usuario.NombreParaMostrar == usuario.UserName)
            {
                usuario.NombreParaMostrar = nombre;
                await _userManager.UpdateAsync(usuario);
            }

            return new(usuario, null);
        }

        public async Task<int> SincronizarCuentasConFichasAsync(CancellationToken cancellationToken = default)
        {
            foreach (var rol in RolesDeCuenta.Administrativos)
                await AsegurarRolAsync(rol);

            var fichasSinCuenta = await _db.Set<Personal>()
                .Where(p => p.UsuarioId == null)
                .OrderBy(p => p.PersonaId)
                .ToListAsync(cancellationToken);

            var creadas = 0;

            foreach (var ficha in fichasSinCuenta)
            {
                var existia = await _userManager.FindByNameAsync(NombreDeUsuario(ficha)) is not null;
                var usuario = await ObtenerOCrearCuentaDeFichaAsync(ficha);

                if (usuario is null)
                    continue;

                if (!existia)
                    creadas++;

                // No se enlaza la cuenta de Microsoft acá: el enlace se hace en el primer ingreso
                // con Microsoft (la ficha se encuentra por su EntraId), que es también el momento
                // en que se importan los roles de Entra ID.
            }

            return creadas;
        }

        /// <summary>
        /// Busca la ficha de una identidad de Microsoft: primero por el identificador de Entra ID
        /// guardado en la ficha y, si no, por el correo institucional (solo para el primer enlace).
        /// </summary>
        private async Task<Personal?> BuscarFichaAsync(string oid, string? correo)
        {
            if (Guid.TryParse(oid, out var entraId))
            {
                var porId = await _db.Set<Personal>().FirstOrDefaultAsync(p => p.EntraId == entraId);
                if (porId is not null)
                    return porId;
            }

            if (string.IsNullOrWhiteSpace(correo))
                return null;

            return await _db.Set<Personal>().FirstOrDefaultAsync(p => p.UPN == correo);
        }

        /// <summary>
        /// Devuelve la cuenta del DNI de la ficha, creándola si no existe, y deja la ficha
        /// vinculada. Varias fichas con el mismo DNI comparten cuenta.
        /// </summary>
        /// <remarks>
        /// Si la ficha ya tiene cuenta, manda esa: el DNI solo se usa para la ficha que todavía
        /// no tiene. Una ficha puede quedar con un DNI que es el usuario de otra persona (al
        /// corregirlo mal, <c>GestionDeCuentas.ActualizarCuentaDeFichaAsync</c> avisa y conserva
        /// la cuenta anterior); buscar por DNI en ese caso metería a alguien en una cuenta ajena.
        /// </remarks>
        private async Task<Usuario?> ObtenerOCrearCuentaDeFichaAsync(Personal ficha)
        {
            if (ficha.UsuarioId is int usuarioId)
            {
                var cuentaDeLaFicha = await _userManager.FindByIdAsync(usuarioId.ToString());
                if (cuentaDeLaFicha is not null)
                    return cuentaDeLaFicha;
            }

            var nombreDeUsuario = NombreDeUsuario(ficha);
            var usuario = await _userManager.FindByNameAsync(nombreDeUsuario);

            if (usuario is null)
            {
                usuario = new Usuario
                {
                    UserName = nombreDeUsuario,
                    NombreParaMostrar = $"{ficha.Nombre} {ficha.Apellido}".Trim()
                };

                // Se crea sin contraseña: hasta que secretaría le asigne una, esa cuenta solo
                // puede entrar con Microsoft.
                var resultado = await _userManager.CreateAsync(usuario);
                if (!resultado.Succeeded)
                {
                    _logger.LogError("No se pudo crear la cuenta de la ficha {PersonaId}: {Errores}",
                        ficha.PersonaId, string.Join("; ", resultado.Errors.Select(e => e.Code)));
                    return null;
                }
            }

            if (ficha.UsuarioId != usuario.Id)
            {
                ficha.UsuarioId = usuario.Id;
                await _db.SaveChangesAsync();
            }

            return usuario;
        }

        private async Task<Usuario?> CrearCuentaSinFichaAsync(string correo, string? nombre)
        {
            var usuario = await _userManager.FindByNameAsync(correo);
            if (usuario is not null)
                return usuario;

            usuario = new Usuario
            {
                UserName = correo,
                Email = correo,
                NombreParaMostrar = string.IsNullOrWhiteSpace(nombre) ? correo : nombre
            };

            var resultado = await _userManager.CreateAsync(usuario);
            if (resultado.Succeeded)
                return usuario;

            _logger.LogError("No se pudo crear la cuenta sin ficha: {Errores}",
                string.Join("; ", resultado.Errors.Select(e => e.Code)));
            return null;
        }

        private async Task EnlazarMicrosoftAsync(Usuario usuario, string oid)
        {
            // Si esa identidad ya está enlazada (a esta cuenta o a otra) no se toca.
            if (await _userManager.FindByLoginAsync(ProveedorMicrosoft, oid) is not null)
                return;

            var resultado = await _userManager.AddLoginAsync(usuario, new UserLoginInfo(ProveedorMicrosoft, oid, ProveedorMicrosoft));
            if (!resultado.Succeeded)
                _logger.LogError("No se pudo enlazar la cuenta {UsuarioId} con Microsoft: {Errores}",
                    usuario.Id, string.Join("; ", resultado.Errors.Select(e => e.Code)));
        }

        /// <summary>
        /// Copia a la cuenta los roles que Entra ID informa en el token. Se llama una sola vez por
        /// cuenta, al enlazarla con Microsoft; después los roles se administran en la app.
        /// </summary>
        private async Task ImportarRolesAsync(Usuario usuario, IEnumerable<string> roles)
        {
            foreach (var rol in roles)
            {
                if (await _userManager.IsInRoleAsync(usuario, rol))
                    continue;

                await AsegurarRolAsync(rol);
                await _userManager.AddToRoleAsync(usuario, rol);
            }
        }

        private async Task AsegurarRolAsync(string rol)
        {
            if (!await _roleManager.RoleExistsAsync(rol))
                await _roleManager.CreateAsync(new IdentityRole<int>(rol));
        }

        private static string NombreDeUsuario(Personal ficha) => ficha.Documento.ToString();

        /// <summary>
        /// Nombre de la persona según Microsoft. Se lee el claim <c>name</c> a propósito:
        /// <c>GetDisplayName()</c> prioriza el correo, y el correo no es un nombre para mostrar.
        /// </summary>
        private static string? NombreDeMicrosoft(ClaimsPrincipal identidad) =>
            identidad.FindFirstValue("name") ?? identidad.FindFirstValue(ClaimTypes.GivenName);
    }
}
