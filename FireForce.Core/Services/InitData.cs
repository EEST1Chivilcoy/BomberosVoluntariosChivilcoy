using Microsoft.EntityFrameworkCore;
using FireForce.Core.Services.Cuentas;
using FireForce.Data;
using FireForce.Data.Models.Usuarios;
using FireForce.Shared.Seguridad;
using Microsoft.AspNetCore.Identity;

namespace FireForce.Core.Services
{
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
            await ApplyMigrations(cancellationToken);
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        /// <summary>
        /// Solo en desarrollo: crea una cuenta de administrador sin ficha para poder usar todo el
        /// sistema en una base local recién creada. Su usuario sale de
        /// <c>Login:AdministradorDeDesarrollo</c> y su contraseña es la de desarrollo.
        /// </summary>
        private static async Task AsegurarAdministradorDeDesarrollo(
            IServiceProvider servicios, UserManager<Usuario> userManager, ILogger logger)
        {
            var nombreDeUsuario = servicios.GetRequiredService<IConfiguration>()["Login:AdministradorDeDesarrollo"];
            if (string.IsNullOrWhiteSpace(nombreDeUsuario))
                return;

            var administrador = await userManager.FindByNameAsync(nombreDeUsuario);
            if (administrador is null)
            {
                administrador = new Usuario { UserName = nombreDeUsuario, NombreParaMostrar = "Administrador de desarrollo" };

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

        private async Task ApplyMigrations(CancellationToken cancellationToken)
        {
            using var scope = _serviceProvider.CreateScope();

            var context = scope.ServiceProvider.GetRequiredService<BomberosDbContext>();
            await context.Database.MigrateAsync(cancellationToken);

            await SincronizarCuentas(scope.ServiceProvider, context.Database.GetDbConnection().DataSource, cancellationToken);
        }

        /// <summary>
        /// Crea las cuentas que falten para las fichas de personal. Las cuentas nacen sin
        /// contraseña; quien hoy entra con Microsoft sigue entrando sin hacer nada, porque en su
        /// primer ingreso la cuenta se enlaza sola por el EntraId de la ficha.
        /// </summary>
        /// <param name="servidorDeLaBase">Servidor al que apunta la cadena de conexión.</param>
        private async Task SincronizarCuentas(IServiceProvider servicios, string servidorDeLaBase, CancellationToken cancellationToken)
        {
            var logger = servicios.GetRequiredService<ILogger<InitData>>();
            var cuentas = servicios.GetRequiredService<ICuentaService>();

            var creadas = await cuentas.SincronizarCuentasConFichasAsync(cancellationToken);
            if (creadas > 0)
                logger.LogInformation("Se crearon {Cantidad} cuentas de usuario para fichas de personal.", creadas);

            // Solo en desarrollo: una contraseña conocida para poder probar el ingreso con DNI.
            // Nunca corre en producción: ahí las contraseñas las asigna secretaría.
            var configuracion = servicios.GetRequiredService<IConfiguration>();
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

            await AsegurarAdministradorDeDesarrollo(servicios, userManager, logger);

            var sinContrasena = await userManager.Users.Where(u => u.PasswordHash == null).ToListAsync(cancellationToken);

            foreach (var usuario in sinContrasena)
            {
                var resultado = await userManager.AddPasswordAsync(usuario, contrasenaDeDesarrollo);
                if (!resultado.Succeeded)
                    logger.LogWarning("No se pudo asignar la contraseña de desarrollo a la cuenta {UsuarioId}: {Errores}",
                        usuario.Id, string.Join("; ", resultado.Errors.Select(e => e.Description)));
            }
        }
    }
}
