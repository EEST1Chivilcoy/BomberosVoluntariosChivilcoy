using Microsoft.EntityFrameworkCore;
using FireForce.Core.Services.Cuentas;
using FireForce.Data;
using FireForce.Data.Models.Usuarios;
using FireForce.Shared.Seguridad;
using Microsoft.AspNetCore.Identity;

namespace FireForce.Core.Services
{
    /// <summary>
    /// Deja la base lista al arrancar: aplica las migraciones pendientes, asegura que existan los
    /// roles y el primer administrador, y en desarrollo siembra cuentas para poder ingresar.
    /// </summary>
    public class InitData : IHostedService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public InitData(IServiceProvider serviceProvider, IWebHostEnvironment webHostEnvironment)
        {
            _serviceProvider = serviceProvider;
            _webHostEnvironment = webHostEnvironment;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            using var scope = _serviceProvider.CreateScope();
            var servicios = scope.ServiceProvider;

            var context = servicios.GetRequiredService<BomberosDbContext>();

            // Una migración que rearma claves foráneas reconstruye tablas enteras, y MySQL no
            // deshace cambios de estructura: si un comando se cortara por los 30 segundos de
            // espera por defecto, la base quedaría a medio migrar. El plazo ampliado vale solo
            // para este contexto, que se descarta al terminar el arranque.
            context.Database.SetCommandTimeout(TimeSpan.FromMinutes(10));
            await context.Database.MigrateAsync(cancellationToken);

            // Los usuarios no se crean solos: los carga un administrador. Lo único que se asegura
            // al arrancar es que el sistema tenga roles y alguien que pueda administrarlo.
            var cuentas = servicios.GetRequiredService<ICuentaService>();
            await cuentas.AsegurarRolesAsync();
            await cuentas.AsegurarAdministradorInicialAsync();

            await SembrarCuentasDeDesarrollo(servicios, context.Database.GetDbConnection().DataSource, cancellationToken);
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        /// <summary>
        /// Solo en desarrollo: un administrador sin ficha y una contraseña conocida para todos los
        /// usuarios que no tienen una, así se puede entrar con el documento de cualquier persona.
        /// </summary>
        /// <param name="servidorDeLaBase">Servidor al que apunta la cadena de conexión.</param>
        private async Task SembrarCuentasDeDesarrollo(IServiceProvider servicios, string servidorDeLaBase, CancellationToken cancellationToken)
        {
            var logger = servicios.GetRequiredService<ILogger<InitData>>();
            var configuracion = servicios.GetRequiredService<IConfiguration>();

            // Nunca corre en producción: ahí las contraseñas las asigna un administrador.
            var contrasenaDeDesarrollo = configuracion["Login:ContrasenaDeDesarrollo"];
            if (!_webHostEnvironment.IsDevelopment() || string.IsNullOrWhiteSpace(contrasenaDeDesarrollo))
                return;

            // Segunda barrera: el entorno Development lo decide cómo se lanza la app, y la base la
            // decide la cadena de conexión. Si alguien apunta su máquina a la base compartida, acá
            // quedarían un administrador y una contraseña que están escritos en el repositorio.
            // Solo se siembra en los servidores listados en Login:ServidoresDeDesarrollo.
            var servidoresDeDesarrollo = configuracion.GetSection("Login:ServidoresDeDesarrollo").Get<string[]>() ?? Array.Empty<string>();
            if (!servidoresDeDesarrollo.Contains(servidorDeLaBase, StringComparer.OrdinalIgnoreCase))
            {
                logger.LogWarning(
                    "No se crean las cuentas de desarrollo: la base está en {Servidor}, que no figura en Login:ServidoresDeDesarrollo.",
                    servidorDeLaBase);
                return;
            }

            var userManager = servicios.GetRequiredService<UserManager<Usuario>>();

            await AsegurarAdministradorDeDesarrollo(configuracion, userManager, logger);

            var sinContrasena = await userManager.Users.Where(u => u.PasswordHash == null).ToListAsync(cancellationToken);

            foreach (var usuario in sinContrasena)
            {
                var resultado = await userManager.AddPasswordAsync(usuario, contrasenaDeDesarrollo);
                if (!resultado.Succeeded)
                    logger.LogWarning("No se pudo asignar la contraseña de desarrollo al usuario {UsuarioId}: {Errores}",
                        usuario.Id, string.Join("; ", resultado.Errors.Select(e => e.Description)));
            }
        }

        /// <summary>
        /// Crea el administrador de desarrollo si no existe. Su documento sale de
        /// <c>Login:AdministradorDeDesarrollo</c> y su contraseña es la de desarrollo.
        /// </summary>
        private static async Task AsegurarAdministradorDeDesarrollo(
            IConfiguration configuracion, UserManager<Usuario> userManager, ILogger logger)
        {
            if (!int.TryParse(configuracion["Login:AdministradorDeDesarrollo"], out var documento))
                return;

            var administrador = await userManager.Users.FirstOrDefaultAsync(u => u.Documento == documento);
            if (administrador is null)
            {
                administrador = new Usuario
                {
                    Documento = documento,
                    UserName = documento.ToString(),
                    Nombre = "Administrador",
                    Apellido = "de desarrollo"
                };

                var creado = await userManager.CreateAsync(administrador);
                if (!creado.Succeeded)
                {
                    logger.LogWarning("No se pudo crear el administrador de desarrollo: {Errores}",
                        string.Join("; ", creado.Errors.Select(e => e.Description)));
                    return;
                }
            }

            if (!await userManager.IsInRoleAsync(administrador, RolesDeCuenta.Administrador))
                await userManager.AddToRoleAsync(administrador, RolesDeCuenta.Administrador);
        }
    }
}
