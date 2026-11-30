using System.Security.Claims;
using FireForce.Data;
using FireForce.Data.Models.Personas.Personal;
using FireForce.Shared.Enums;
using FireForce.Shared.Enums.Discriminadores;
using FireForce.Shared.Seguridad;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;

namespace FireForce.Client.Services
{
    /// <summary>
    /// Dice quién está usando el sistema, sin importar si entró con DNI y contraseña o con
    /// Microsoft. Es la única fuente para registrar la autoría de una acción.
    /// </summary>
    public interface IUsuarioActual
    {
        /// <summary>
        /// Devuelve los datos de la cuenta con sesión iniciada, o <c>null</c> si no hay sesión o si
        /// se está usando el usuario ficticio de desarrollo (que no tiene cuenta).
        /// </summary>
        Task<DatosDeUsuarioActual?> ObtenerAsync();
    }

    /// <summary>Una ficha de personal que pertenece a la cuenta con sesión iniciada.</summary>
    /// <param name="DeBaja">Solo aplica a bomberos: <c>true</c> si está dado de baja.</param>
    public record FichaDeUsuario(int PersonaId, TipoPersonal Tipo, string NombreCompleto, bool DeBaja);

    /// <summary>Datos de la cuenta con sesión iniciada.</summary>
    /// <param name="MetodoDeIngreso">Cómo inició la sesión: <c>pwd</c> (contraseña) o <c>Microsoft</c>.</param>
    /// <param name="ConSegundoFactor">Si el ingreso incluyó un segundo factor (app de autenticación o el de Microsoft).</param>
    public record DatosDeUsuarioActual(
        int UsuarioId,
        string NombreParaMostrar,
        bool EsAdministrativo,
        string? MetodoDeIngreso,
        bool ConSegundoFactor,
        IReadOnlyList<string> Roles,
        IReadOnlyList<FichaDeUsuario> Fichas)
    {
        /// <summary>
        /// La ficha de bombero de la cuenta, si tiene: se prefiere la que no está de baja. Un ex
        /// bombero que integra la comisión conserva su ficha de bombero dada de baja.
        /// </summary>
        public FichaDeUsuario? FichaDeBombero =>
            Fichas.Where(f => f.Tipo == TipoPersonal.Bombero).OrderBy(f => f.DeBaja).FirstOrDefault();
    }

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

            // El usuario ficticio de desarrollo no tiene un id numérico: no es una cuenta real.
            if (!int.TryParse(usuario.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId))
                return null;

            // Contexto propio por operación: el contexto scoped del circuito no admite consultas
            // simultáneas, y este servicio se llama desde cualquier componente.
            await using var db = await _fabricaDeContexto.CreateDbContextAsync();

            var personal = await db.Set<Personal>()
                .AsNoTracking()
                .Where(p => p.UsuarioId == usuarioId)
                .ToListAsync();

            var fichas = personal
                .Select(p => new FichaDeUsuario(
                    p.PersonaId,
                    p.Tipo,
                    $"{p.Apellido}, {p.Nombre}",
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
