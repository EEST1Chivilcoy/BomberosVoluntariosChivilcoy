using Microsoft.EntityFrameworkCore;
using FireForce.Core.Services.Cuentas;
using FireForce.Data;
using FireForce.Data.Models.Usuarios;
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

        private async Task ApplyMigrations(CancellationToken cancellationToken)
        {
            using var scope = _serviceProvider.CreateScope();

            var context = scope.ServiceProvider.GetRequiredService<BomberosDbContext>();
            await context.Database.MigrateAsync(cancellationToken);

            await SincronizarCuentas(scope.ServiceProvider, cancellationToken);
        }

        /// <summary>
        /// Crea las cuentas que falten para las fichas de personal. Las cuentas nacen sin
        /// contraseña; quien hoy entra con Microsoft sigue entrando sin hacer nada, porque en su
        /// primer ingreso la cuenta se enlaza sola por el EntraId de la ficha.
        /// </summary>
        private async Task SincronizarCuentas(IServiceProvider servicios, CancellationToken cancellationToken)
        {
            var logger = servicios.GetRequiredService<ILogger<InitData>>();
            var cuentas = servicios.GetRequiredService<ICuentaService>();

            var creadas = await cuentas.SincronizarCuentasConFichasAsync(cancellationToken);
            if (creadas > 0)
                logger.LogInformation("Se crearon {Cantidad} cuentas de usuario para fichas de personal.", creadas);

            // Solo en desarrollo: una contraseña conocida para poder probar el ingreso con DNI.
            // Nunca corre en producción: ahí las contraseñas las asigna secretaría.
            var contrasenaDeDesarrollo = servicios.GetRequiredService<IConfiguration>()["Login:ContrasenaDeDesarrollo"];
            if (!_webHostEnvironment.IsDevelopment() || string.IsNullOrWhiteSpace(contrasenaDeDesarrollo))
                return;

            var userManager = servicios.GetRequiredService<UserManager<Usuario>>();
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
