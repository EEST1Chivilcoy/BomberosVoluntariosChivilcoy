using FireForce.Data;
using FireForce.Shared.DTOs.SitioPublico;
using FireForce.Shared.Enums;
using FireForce.Shared.Enums.Personal.ComisionDirectiva;
using FireForce.Shared.Extensions;
using FireForce.Shared.Services;
using Microsoft.EntityFrameworkCore;

namespace FireForce.Core.Services.SitioPublico
{
    /// <inheritdoc cref="ISitioPublicoService"/>
    public class SitioPublicoService : ISitioPublicoService
    {
        private readonly IDbContextFactory<BomberosDbContext> _fabrica;

        public SitioPublicoService(IDbContextFactory<BomberosDbContext> fabrica)
        {
            _fabrica = fabrica;
        }

        public async Task<PersonalDelSitioPublico> ObtenerPersonalAsync()
        {
            await using var context = await _fabrica.CreateDbContextAsync();

            // El mismo criterio que ImagenService.ObtenerFotoDelSitioPublicoAsync.
            var bomberos = await context.Bomberos
                .AsNoTracking()
                .Where(b => b.Estado == EstadoBombero.CuerpoActivo || b.Estado == EstadoBombero.Reserva)
                .Select(b => new
                {
                    b.Usuario.Nombre,
                    b.Usuario.Apellido,
                    b.Grado,
                    b.Estado,
                    b.FechaAceptacion,
                    FotoId = b.Usuario.Imagen != null ? (int?)b.Usuario.Imagen.ImagenId : null,
                })
                .ToListAsync();

            var comision = await context.ComisionDirectivas
                .AsNoTracking()
                .Where(c => c.Estado == EstadoComisionDirectiva.Activo)
                .Select(c => new
                {
                    c.Usuario.Nombre,
                    c.Usuario.Apellido,
                    c.Grado,
                    FotoId = c.Usuario.Imagen != null ? (int?)c.Usuario.Imagen.ImagenId : null,
                })
                .ToListAsync();

            var hoy = DateTime.Today;
            PersonaDelSitioPublico DeBombero(string nombre, string apellido, EscalafonJerarquico grado, DateTime? aceptacion, int? fotoId) =>
                new($"{nombre} {apellido}", grado.GetDisplayName(), GrupoDeBombero(grado), (int)grado,
                    // Sin fecha de ingreso cargada no se muestra la antigüedad: "0 años" sería inventarla.
                    aceptacion is DateTime ingreso ? AniosDesde(ingreso, hoy) : null,
                    fotoId);

            List<PersonaDelSitioPublico> Bomberos(EstadoBombero estado, bool soloAspirantes = false) => bomberos
                .Where(b => b.Estado == estado && (!soloAspirantes || b.Grado == EscalafonJerarquico.Aspirante))
                .OrderBy(b => soloAspirantes ? 0 : (int)b.Grado)
                .ThenBy(b => b.Apellido)
                .Select(b => DeBombero(b.Nombre, b.Apellido, b.Grado, b.FechaAceptacion, b.FotoId))
                .ToList();

            var miembros = comision
                .OrderBy(c => c.Grado)
                .Select(c => new PersonaDelSitioPublico(
                    $"{c.Nombre} {c.Apellido}",
                    c.Grado.GetDisplayName(),
                    c.Grado <= GradoComisionDirectiva.IntendenteDeSede ? "Mesa directiva" : "Vocales y revisores de cuentas",
                    (int)c.Grado,
                    null,
                    c.FotoId))
                .ToList();

            return new PersonalDelSitioPublico(
                Bomberos(EstadoBombero.CuerpoActivo),
                Bomberos(EstadoBombero.Reserva),
                miembros,
                Bomberos(EstadoBombero.CuerpoActivo, soloAspirantes: true));
        }

        private static string GrupoDeBombero(EscalafonJerarquico grado) => grado switch
        {
            EscalafonJerarquico.Jefe or EscalafonJerarquico.Segundojefe => "Jefatura",
            EscalafonJerarquico.PrimerOficial or EscalafonJerarquico.SegundoOficial or EscalafonJerarquico.TercerOficial => "Oficiales",
            EscalafonJerarquico.Bombero => "Bomberos",
            EscalafonJerarquico.Aspirante => "Aspirantes",
            _ => "Suboficiales"
        };

        private static int AniosDesde(DateTime ingreso, DateTime hoy)
        {
            var anios = hoy.Year - ingreso.Year;
            if (ingreso.Date > hoy.AddYears(-anios))
                anios--;
            return anios;
        }
    }
}
