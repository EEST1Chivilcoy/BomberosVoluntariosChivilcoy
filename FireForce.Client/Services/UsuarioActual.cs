using System.Security.Claims;
using FireForce.Data;
using FireForce.Data.Models.Fichas;
using FireForce.Shared.Enums;
using FireForce.Shared.Enums.Discriminadores;
using FireForce.Shared.Seguridad;
using FireForce.Shared.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;

namespace FireForce.Client.Services
{
    /// <inheritdoc cref="IUsuarioActual"/>
    public class UsuarioActual : IUsuarioActual
    {
        private readonly AuthenticationStateProvider _estadoDeAutenticacion;
        private readonly IDbContextFactory<BomberosDbContext> _fabricaDeContexto;

        public UsuarioActual(
            AuthenticationStateProvider estadoDeAutenticacion,
            IDbContextFactory<BomberosDbContext> fabricaDeContexto)
        {
            _estadoDeAutenticacion = estadoDeAutenticacion;
            _fabricaDeContexto = fabricaDeContexto;
        }

        public async Task<DatosDeUsuarioActual?> ObtenerAsync()
        {
            var estado = await _estadoDeAutenticacion.GetAuthenticationStateAsync();
            var usuario = estado.User;

            if (usuario.Identity?.IsAuthenticated != true)
                return null;

            // Toda sesión es de una cuenta de Identity, cuyo id es numérico.
            if (!int.TryParse(usuario.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId))
                return null;

            // Contexto propio por operación: el contexto scoped del circuito no admite consultas
            // simultáneas, y este servicio se llama desde cualquier componente.
            await using var db = await _fabricaDeContexto.CreateDbContextAsync();

            var personal = await db.Fichas
                .AsNoTracking()
                .Where(p => p.UsuarioId == usuarioId)
                .ToListAsync();

            var fichas = personal
                .Select(p => new FichaDeUsuario(
                    p.FichaId,
                    p.Tipo,
                    p.Usuario.ApellidoYNombre,
                    p is Bombero { Estado: EstadoBombero.Baja or EstadoBombero.BajaPorFallecimiento }))
                .ToList();

            return new DatosDeUsuarioActual(
                usuarioId,
                usuario.FindFirstValue(ClaimsDeCuenta.NombreParaMostrar) ?? "Usuario",
                usuario.HasClaim(ClaimsDeCuenta.Administrativo, "true"),
                usuario.FindFirstValue(ClaimTypes.AuthenticationMethod),
                usuario.HasClaim("amr", "mfa"),
                usuario.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList(),
                fichas);
        }
    }
}
