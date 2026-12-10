using System.Security.Claims;
using FireForce.Data;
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
        /// del enlace es el <c>oid</c> de Entra ID, que es inmutable.
        /// </summary>
        public const string ProveedorMicrosoft = "Microsoft";

        private readonly UserManager<Usuario> _userManager;
        private readonly RoleManager<IdentityRole<int>> _roleManager;
        private readonly BomberosDbContext _db;
        private readonly IConfiguration _configuracion;
        private readonly ILogger<CuentaService> _logger;

        public CuentaService(
            UserManager<Usuario> userManager,
            RoleManager<IdentityRole<int>> roleManager,
            BomberosDbContext db,
            IConfiguration configuracion,
            ILogger<CuentaService> logger)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _db = db;
            _configuracion = configuracion;
            _logger = logger;
        }

        public async Task<bool> EsAdministrativoAsync(Usuario usuario)
        {
            var roles = await _userManager.GetRolesAsync(usuario);
            if (roles.Any(r => RolesDeCuenta.Administrativos.Contains(r, StringComparer.OrdinalIgnoreCase)))
                return true;

            var fichas = await _db.Fichas
                .Where(f => f.UsuarioId == usuario.Id)
                .Select(f => f.FichaId)
                .ToListAsync();

            if (fichas.Count == 0)
                return false;

            // Encargado no es un rol que se asigna: sale de los datos. Así no hay dos lugares que
            // mantener sincronizados cuando cambia el encargado de una dependencia o de un móvil.
            return await _db.Dependencias.AnyAsync(d => fichas.Contains(d.EncargadoId))
                || await _db.VehiculoSalidas.AnyAsync(v => v.EncargadoId != null && fichas.Contains(v.EncargadoId.Value));
        }

        public async Task<ResultadoIngresoMicrosoft> ResolverCuentaDeMicrosoftAsync(ClaimsPrincipal identidadMicrosoft)
        {
            var oid = identidadMicrosoft.GetObjectId();

            if (string.IsNullOrEmpty(oid))
                return new(null, ErroresDeIngreso.MicrosoftFallo);

            // La app es de un solo tenant y el handler ya valida el emisor; esto es una segunda
            // barrera, porque más abajo se confía en el correo para el primer enlace.
            if (!string.Equals(identidadMicrosoft.GetTenantId(), _configuracion["AzureAd:TenantId"], StringComparison.OrdinalIgnoreCase))
                return new(null, ErroresDeIngreso.MicrosoftOtroTenant);

            // Camino normal: la identidad ya está enlazada a un usuario.
            var usuario = await _userManager.FindByLoginAsync(ProveedorMicrosoft, oid);
            if (usuario is not null)
                return new(usuario, null);

            // Primer ingreso con Microsoft: entra solo quien tiene cargado ese correo institucional
            // por un administrador. No se crean usuarios ni se asignan roles desde acá.
            var correo = CorreoInstitucional.Normalizar(
                identidadMicrosoft.FindFirstValue("preferred_username")
                ?? identidadMicrosoft.FindFirstValue(ClaimTypes.Upn)
                ?? identidadMicrosoft.FindFirstValue(ClaimTypes.Email));

            usuario = correo is null
                ? null
                : await _userManager.Users.FirstOrDefaultAsync(u => u.CorreoInstitucional == correo);

            if (usuario is null)
            {
                _logger.LogWarning("Ingreso con Microsoft rechazado: la identidad {Oid} no corresponde a ningún usuario.", oid);
                return new(null, ErroresDeIngreso.MicrosoftSinCuenta);
            }

            // El correo vale una sola vez. Un correo se puede reasignar a otra persona en el
            // tenant: si el usuario ya tiene una identidad enlazada, otra con el mismo correo no
            // entra. Para cambiarla, un administrador tiene que desenlazar la anterior.
            if ((await _userManager.GetLoginsAsync(usuario)).Any(l => l.LoginProvider == ProveedorMicrosoft))
            {
                _logger.LogWarning(
                    "Ingreso con Microsoft rechazado: la identidad {Oid} coincide por correo con el usuario {UsuarioId}, que ya está enlazado a otra identidad.",
                    oid, usuario.Id);
                return new(null, ErroresDeIngreso.MicrosoftSinCuenta);
            }

            var enlace = await _userManager.AddLoginAsync(usuario, new UserLoginInfo(ProveedorMicrosoft, oid, ProveedorMicrosoft));
            if (!enlace.Succeeded)
            {
                _logger.LogError("No se pudo enlazar el usuario {UsuarioId} con Microsoft: {Errores}",
                    usuario.Id, string.Join("; ", enlace.Errors.Select(e => e.Code)));
                return new(null, ErroresDeIngreso.MicrosoftFallo);
            }

            return new(usuario, null);
        }

        public async Task AsegurarRolesAsync()
        {
            foreach (var rol in RolesDeCuenta.Administrativos)
            {
                if (!await _roleManager.RoleExistsAsync(rol))
                    await _roleManager.CreateAsync(new IdentityRole<int>(rol));
            }
        }

        public async Task AsegurarAdministradorInicialAsync()
        {
            // Solo actúa mientras el sistema no tenga ningún administrador. Con uno cargado, esta
            // configuración deja de tener efecto: los roles se administran en la pantalla Usuarios.
            if ((await _userManager.GetUsersInRoleAsync(RolesDeCuenta.Administrador)).Count > 0)
                return;

            var inicial = _configuracion.GetSection("Login:AdministradorInicial").Get<AdministradorInicial>();
            if (inicial is null || (inicial.Documento is null && string.IsNullOrWhiteSpace(inicial.Correo)))
            {
                _logger.LogWarning(
                    "El sistema no tiene ningún administrador y no hay uno configurado en Login:AdministradorInicial. Nadie puede administrar usuarios.");
                return;
            }

            var correo = CorreoInstitucional.Normalizar(inicial.Correo);

            // Puede ser una persona que ya existe (por su documento o por su correo) o una nueva.
            Usuario? usuario = null;
            if (inicial.Documento is int documento)
                usuario = await _userManager.Users.FirstOrDefaultAsync(u => u.Documento == documento);
            if (usuario is null && correo is not null)
                usuario = await _userManager.Users.FirstOrDefaultAsync(u => u.CorreoInstitucional == correo);

            if (usuario is null)
            {
                if (inicial.Documento is not int documentoNuevo)
                {
                    _logger.LogError(
                        "Login:AdministradorInicial indica el correo {Correo}, pero ningún usuario lo tiene. Para crear el usuario hace falta también el documento.",
                        correo);
                    return;
                }

                usuario = new Usuario
                {
                    Documento = documentoNuevo,
                    UserName = documentoNuevo.ToString(),
                    Nombre = string.IsNullOrWhiteSpace(inicial.Nombre) ? "Administrador" : inicial.Nombre.Trim(),
                    Apellido = inicial.Apellido?.Trim() ?? string.Empty,
                };

                var creado = await _userManager.CreateAsync(usuario);
                if (!creado.Succeeded)
                {
                    _logger.LogError("No se pudo crear el administrador inicial: {Errores}",
                        string.Join("; ", creado.Errors.Select(e => e.Description)));
                    return;
                }
            }

            // Acceso: correo institucional (Microsoft), contraseña temporal, o los dos.
            if (correo is not null && usuario.CorreoInstitucional is null
                && !await _userManager.Users.AnyAsync(u => u.CorreoInstitucional == correo))
            {
                usuario.CorreoInstitucional = correo;
                await _userManager.UpdateAsync(usuario);
            }

            if (!string.IsNullOrEmpty(inicial.Contrasena) && !await _userManager.HasPasswordAsync(usuario))
            {
                var conContrasena = await _userManager.AddPasswordAsync(usuario, inicial.Contrasena);
                if (conContrasena.Succeeded)
                {
                    // Está escrita en la configuración: se cambia en el primer ingreso.
                    usuario.DebeCambiarContrasena = true;
                    await _userManager.UpdateAsync(usuario);
                }
                else
                {
                    _logger.LogError("No se pudo asignar la contraseña del administrador inicial: {Errores}",
                        string.Join("; ", conContrasena.Errors.Select(e => e.Description)));
                }
            }

            await _userManager.AddToRoleAsync(usuario, RolesDeCuenta.Administrador);
            _logger.LogInformation("El usuario {UsuarioId} quedó como administrador inicial del sistema.", usuario.Id);
        }

        /// <summary>Sección <c>Login:AdministradorInicial</c> de la configuración.</summary>
        private sealed class AdministradorInicial
        {
            public int? Documento { get; set; }
            public string? Nombre { get; set; }
            public string? Apellido { get; set; }
            public string? Correo { get; set; }
            public string? Contrasena { get; set; }
        }
    }
}
