using System.Globalization;
using System.Text;
using FireForce.Data;
using FireForce.Shared.DTOs.Personal;
using FireForce.Shared.Enums;
using FireForce.Shared.Enums.Discriminadores;
using FireForce.Shared.Enums.Personal.Cobrador;
using FireForce.Shared.Enums.Personal.ComisionDirectiva;
using FireForce.Shared.Extensions;
using FireForce.Shared.Resultados;
using FireForce.Shared.Services;
using Microsoft.EntityFrameworkCore;

namespace FireForce.Core.Services.Personal
{
    /// <inheritdoc cref="IPersonalService"/>
    public class PersonalService : IPersonalService
    {
        private readonly IDbContextFactory<BomberosDbContext> _fabrica;

        public PersonalService(IDbContextFactory<BomberosDbContext> fabrica)
        {
            _fabrica = fabrica;
        }

        public async Task<IReadOnlyList<BomberoParaLista>> ObtenerBomberosAsync(EstadoBombero estado, string? busqueda = null)
        {
            var (numero, texto) = Busqueda(busqueda);

            await using var context = await _fabrica.CreateDbContextAsync();
            var consulta = context.Bomberos.AsNoTracking().Where(b => b.Estado == estado);
            if (numero is int legajo)
                consulta = consulta.Where(b => b.NumeroLegajo == legajo);

            var filas = await consulta
                .OrderBy(b => b.Grado)
                .ThenBy(b => b.Ascensos.Max(a => (DateOnly?)a.FechaAscenso))
                .ThenByDescending(b => b.FechaAceptacion)
                .Select(b => new
                {
                    b.FichaId,
                    b.NumeroLegajo,
                    b.Usuario.Nombre,
                    b.Usuario.Apellido,
                    b.Grado,
                    b.Estado,
                    ImagenId = b.Usuario.Imagen != null ? (int?)b.Usuario.Imagen.ImagenId : null,
                })
                .ToListAsync();

            return filas
                .Where(b => texto is null || Coincide(texto, b.Nombre, b.Apellido, b.Grado.GetDisplayName()))
                .Select(b => new BomberoParaLista(b.FichaId, b.NumeroLegajo, b.Nombre, b.Apellido, b.Grado, b.Estado, b.ImagenId))
                .ToList();
        }

        public async Task<IReadOnlyList<MiembroDeComisionParaLista>> ObtenerMiembrosDeComisionAsync(EstadoComisionDirectiva estado, string? busqueda = null)
        {
            var (numero, texto) = Busqueda(busqueda);

            await using var context = await _fabrica.CreateDbContextAsync();
            var consulta = context.ComisionDirectivas.AsNoTracking().Where(c => c.Estado == estado);
            if (numero is int documento)
                consulta = consulta.Where(c => c.Usuario.Documento == documento);

            var filas = await consulta
                .Select(c => new
                {
                    c.FichaId,
                    c.Usuario.Documento,
                    c.Usuario.Nombre,
                    c.Usuario.Apellido,
                    c.Grado,
                    c.Estado,
                    ImagenId = c.Usuario.Imagen != null ? (int?)c.Usuario.Imagen.ImagenId : null,
                })
                .ToListAsync();

            // El grado se guarda como texto: ordenado en la base saldría alfabético.
            return filas
                .Where(c => texto is null || Coincide(texto, c.Nombre, c.Apellido, c.Grado.GetDisplayName()))
                .OrderBy(c => c.Grado)
                .ThenBy(c => c.Apellido)
                .ThenBy(c => c.Nombre)
                .Select(c => new MiembroDeComisionParaLista(c.FichaId, c.Documento, c.Nombre, c.Apellido, c.Grado, c.Estado, c.ImagenId))
                .ToList();
        }

        public async Task<IReadOnlyList<CobradorParaLista>> ObtenerCobradoresAsync(EstadoCobrador estado, string? busqueda = null)
        {
            var (numero, texto) = Busqueda(busqueda);

            await using var context = await _fabrica.CreateDbContextAsync();
            var consulta = context.Cobradores.AsNoTracking().Where(c => c.Estado == estado);
            if (numero is int documento)
                consulta = consulta.Where(c => c.Usuario.Documento == documento);

            var filas = await consulta
                .OrderBy(c => c.Usuario.Apellido)
                .ThenBy(c => c.Usuario.Nombre)
                .Select(c => new
                {
                    c.FichaId,
                    c.Usuario.Documento,
                    c.Usuario.Nombre,
                    c.Usuario.Apellido,
                    c.ZonasAsignadas,
                    c.Estado,
                    ImagenId = c.Usuario.Imagen != null ? (int?)c.Usuario.Imagen.ImagenId : null,
                })
                .ToListAsync();

            return filas
                .Where(c => texto is null || Coincide(texto, c.Nombre, c.Apellido))
                .Select(c => new CobradorParaLista(c.FichaId, c.Documento, c.Nombre, c.Apellido, c.ZonasAsignadas, c.Estado, c.ImagenId))
                .ToList();
        }

        public async Task<Resultado<FichaDetalle>> ObtenerDetalleAsync(int fichaId)
        {
            await using var context = await _fabrica.CreateDbContextAsync();

            var ficha = await context.Fichas
                .AsNoTracking()
                .Where(f => f.FichaId == fichaId)
                .Select(f => new FichaDetalle
                {
                    Id = f.FichaId,
                    Tipo = f.Tipo,
                    Nombre = f.Usuario.Nombre,
                    Apellido = f.Usuario.Apellido,
                    Documento = f.Usuario.Documento,
                    FechaNacimiento = f.Usuario.FechaNacimiento,
                    LugarNacimiento = f.Usuario.LugarNacimiento,
                    Direccion = f.Usuario.Direccion,
                    Sexo = f.Usuario.Sexo,
                    GrupoSanguineo = f.Usuario.GrupoSanguineo,
                    TelefonoCelular = f.Usuario.Contacto != null ? f.Usuario.Contacto.TelefonoCel : null,
                    TelefonoLaboral = f.Usuario.Contacto != null ? f.Usuario.Contacto.TelefonoLaboral : null,
                    Email = f.Usuario.Contacto != null ? f.Usuario.Contacto.Email : null,
                    ImagenId = f.Usuario.Imagen != null ? (int?)f.Usuario.Imagen.ImagenId : null,
                    FechaAceptacion = f.FechaAceptacion,
                })
                .SingleOrDefaultAsync();

            if (ficha is null)
                return FichaNoEncontrada();

            // Las dos lecturas no van en una transacción: si la ficha se borra entre una y otra,
            // la segunda no la encuentra y se responde lo mismo que si no existiera.

            switch (ficha.Tipo)
            {
                case TipoFicha.Bombero:
                    var bombero = await context.Bomberos
                        .AsNoTracking()
                        .Where(b => b.FichaId == fichaId)
                        .Select(b => new BomberoDetalle(
                            b.NumeroLegajo, b.Dotacion, b.Grado, b.Estado, b.NumeroIoma, b.Chofer,
                            b.VencimientoRegistro, b.Altura, b.Peso, b.NivelEstudios, b.Profesion, b.Observaciones))
                        .SingleOrDefaultAsync();
                    return bombero is null ? FichaNoEncontrada() : Resultado.ConValor(ficha with { Bombero = bombero });

                case TipoFicha.ComisionDirectiva:
                    var miembro = await context.ComisionDirectivas
                        .AsNoTracking()
                        .Where(c => c.FichaId == fichaId)
                        .Select(c => new MiembroDeComisionDetalle(c.Grado, c.Estado))
                        .SingleOrDefaultAsync();
                    return miembro is null ? FichaNoEncontrada() : Resultado.ConValor(ficha with { Comision = miembro });

                case TipoFicha.Cobrador:
                    var cobrador = await context.Cobradores
                        .AsNoTracking()
                        .Where(c => c.FichaId == fichaId)
                        .Select(c => new CobradorDetalle(c.ZonasAsignadas, c.Estado))
                        .SingleOrDefaultAsync();
                    return cobrador is null ? FichaNoEncontrada() : Resultado.ConValor(ficha with { Cobrador = cobrador });

                default:
                    return Resultado.ConValor(ficha);
            }
        }

        private static Problema FichaNoEncontrada() =>
            Problema.NoEncontrado(CodigosDePersonal.FichaNoEncontrada, "La ficha ya no existe.");

        /// <summary>
        /// Separa la búsqueda: un número busca el legajo o el documento exacto; un texto, en los
        /// nombres. Vacía, no filtra.
        /// </summary>
        private static (int? Numero, string? Texto) Busqueda(string? busqueda)
        {
            var limpia = busqueda?.Trim();
            if (string.IsNullOrEmpty(limpia))
                return (null, null);
            return int.TryParse(limpia, NumberStyles.None, CultureInfo.InvariantCulture, out var numero)
                ? (numero, null)
                : (null, SinAcentos(limpia));
        }

        /// <summary>
        /// Si alguno de los <paramref name="campos"/> contiene <paramref name="texto"/>, sin
        /// distinguir mayúsculas ni acentos. Se compara en memoria y no en la base, porque en SQL
        /// depende de la colación de cada columna.
        /// </summary>
        private static bool Coincide(string texto, params string[] campos) =>
            campos.Any(campo => SinAcentos(campo).Contains(texto, StringComparison.OrdinalIgnoreCase));

        private static string SinAcentos(string texto)
        {
            var descompuesto = texto.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(descompuesto.Length);
            foreach (var c in descompuesto)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }
    }
}
