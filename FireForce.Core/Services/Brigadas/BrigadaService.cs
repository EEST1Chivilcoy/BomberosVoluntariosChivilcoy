using FireForce.Client.Services;
using FireForce.Core.Services.Comun;
using FireForce.Data;
using FireForce.Data.Models.Grupos.Brigadas;
using FireForce.Shared.DTOs.Brigadas;
using FireForce.Shared.Resultados;
using FireForce.Shared.Services;
using FireForce.Shared.Validacion;
using Microsoft.EntityFrameworkCore;

namespace FireForce.Core.Services.Brigadas
{
    /// <inheritdoc cref="IBrigadaService"/>
    public class BrigadaService : IBrigadaService
    {
        private readonly IDbContextFactory<BomberosDbContext> _fabrica;
        private readonly IUsuarioActual _usuarioActual;
        private readonly ILogger<BrigadaService> _logger;

        public BrigadaService(IDbContextFactory<BomberosDbContext> fabrica, IUsuarioActual usuarioActual, ILogger<BrigadaService> logger)
        {
            _fabrica = fabrica;
            _usuarioActual = usuarioActual;
            _logger = logger;
        }

        public async Task<IReadOnlyList<BrigadaParaLista>> ObtenerTodasAsync()
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            return await context.Brigadas
                .AsNoTracking()
                .OrderBy(b => b.NombreBrigada)
                .Select(b => new BrigadaParaLista(
                    b.BrigadaId,
                    b.NombreBrigada,
                    b.Encargado.Usuario.Apellido + ", " + b.Encargado.Usuario.Nombre))
                .ToListAsync();
        }

        public async Task<Resultado<DatosDeBrigada>> ObtenerParaEditarAsync(int id)
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            var datos = await context.Brigadas
                .AsNoTracking()
                .Where(b => b.BrigadaId == id)
                .Select(b => new DatosDeBrigada { Nombre = b.NombreBrigada, EncargadoId = b.Encargado.FichaId })
                .FirstOrDefaultAsync();

            if (datos is null)
                return NoEncontrada();

            return Resultado.ConValor(datos);
        }

        public async Task<Resultado<int>> AgregarAsync(DatosDeBrigada datos)
        {
            ArgumentNullException.ThrowIfNull(datos);

            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            var nombre = datos.Nombre!.Trim();

            await using var context = await _fabrica.CreateDbContextAsync();

            var encargado = await context.Bomberos.FirstOrDefaultAsync(b => b.FichaId == datos.EncargadoId);
            if (encargado is null)
                return EncargadoInexistente();

            if (await ExisteOtraConElNombreAsync(context, nombre, idExcluido: null))
                return NombreRepetido(nombre);

            var brigada = new Brigada { NombreBrigada = nombre, Encargado = encargado };
            context.Brigadas.Add(brigada);

            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ErroresDeBase.EsValorRepetido(ex))
            {
                return NombreRepetido(nombre);
            }

            await RegistrarAutoriaAsync("dio de alta", brigada.BrigadaId);

            return Resultado.ConValor(brigada.BrigadaId);
        }

        public async Task<Resultado> EditarAsync(int id, DatosDeBrigada datos)
        {
            ArgumentNullException.ThrowIfNull(datos);

            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            var nombre = datos.Nombre!.Trim();

            await using var context = await _fabrica.CreateDbContextAsync();

            var brigada = await context.Brigadas.FirstOrDefaultAsync(b => b.BrigadaId == id);
            if (brigada is null)
                return NoEncontrada();

            var encargado = await context.Bomberos.FirstOrDefaultAsync(b => b.FichaId == datos.EncargadoId);
            if (encargado is null)
                return EncargadoInexistente();

            if (await ExisteOtraConElNombreAsync(context, nombre, idExcluido: id))
                return NombreRepetido(nombre);

            brigada.NombreBrigada = nombre;
            brigada.Encargado = encargado;

            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                // Otra persona la borró entre la lectura y el guardado.
                return NoEncontrada();
            }
            catch (DbUpdateException ex) when (ErroresDeBase.EsValorRepetido(ex))
            {
                return NombreRepetido(nombre);
            }

            await RegistrarAutoriaAsync("editó", id);

            return Resultado.Ok();
        }

        public async Task<Resultado> EliminarAsync(int id)
        {
            await using var context = await _fabrica.CreateDbContextAsync();

            var brigada = await context.Brigadas.FirstOrDefaultAsync(b => b.BrigadaId == id);
            if (brigada is null)
                return NoEncontrada();

            // Los integrantes se borran en cascada (BomberosPorBrigada).
            context.Brigadas.Remove(brigada);
            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return NoEncontrada();
            }

            await RegistrarAutoriaAsync("borró", id);

            return Resultado.Ok();
        }

        public async Task<Resultado<BrigadaParaIntegrantes>> ObtenerIntegrantesAsync(int brigadaId)
        {
            await using var context = await _fabrica.CreateDbContextAsync();

            var brigada = await context.Brigadas
                .AsNoTracking()
                .Where(b => b.BrigadaId == brigadaId)
                .Select(b => new { b.BrigadaId, b.NombreBrigada, EncargadoId = b.Encargado.FichaId })
                .FirstOrDefaultAsync();
            if (brigada is null)
                return NoEncontrada();

            var integranteIds = await context.BomberosPorBrigada
                .Where(bb => bb.BrigadaId == brigadaId)
                .Select(bb => bb.BomberoId)
                .ToListAsync();

            // Ordenado antes de proyectar: un OrderBy sobre el record no se traduce a SQL.
            var bomberos = await context.Bomberos
                .AsNoTracking()
                .OrderBy(b => b.Usuario.Apellido)
                .ThenBy(b => b.Usuario.Nombre)
                .Select(b => new IntegranteDeBrigada(b.FichaId, b.NumeroLegajo, b.Usuario.Apellido + ", " + b.Usuario.Nombre))
                .ToListAsync();

            var integrantes = bomberos.Where(b => integranteIds.Contains(b.BomberoId)).ToList();
            var candidatos = bomberos
                .Where(b => b.BomberoId != brigada.EncargadoId && !integranteIds.Contains(b.BomberoId))
                .ToList();

            return Resultado.ConValor(new BrigadaParaIntegrantes(brigada.BrigadaId, brigada.NombreBrigada, integrantes, candidatos));
        }

        public async Task<Resultado> AgregarIntegrantesAsync(int brigadaId, IReadOnlyCollection<int> bomberoIds)
        {
            ArgumentNullException.ThrowIfNull(bomberoIds);

            var ids = bomberoIds.Distinct().ToList();
            if (ids.Count == 0)
                return Problema.Validacion(new Dictionary<string, string[]> { [string.Empty] = new[] { "Elegí al menos un bombero." } });

            await using var context = await _fabrica.CreateDbContextAsync();

            var encargadoId = await context.Brigadas
                .Where(b => b.BrigadaId == brigadaId)
                .Select(b => (int?)b.Encargado.FichaId)
                .FirstOrDefaultAsync();
            if (encargadoId is null)
                return NoEncontrada();

            var bomberos = await context.Bomberos
                .AsNoTracking()
                .Where(b => ids.Contains(b.FichaId))
                .Select(b => new { b.FichaId, ApellidoYNombre = b.Usuario.Apellido + ", " + b.Usuario.Nombre })
                .ToListAsync();
            if (bomberos.Count != ids.Count)
                return Problema.ReglaDeNegocio(CodigosDeBrigadas.BomberoInexistente, "Alguno de los bomberos elegidos ya no existe. Recargá la lista.");

            if (bomberos.FirstOrDefault(b => b.FichaId == encargadoId) is { } encargado)
                return Problema.ReglaDeNegocio(CodigosDeBrigadas.EsElEncargado, $"{encargado.ApellidoYNombre} es el encargado de la brigada: no se agrega como integrante.");

            var yaIntegran = await context.BomberosPorBrigada
                .Where(bb => bb.BrigadaId == brigadaId && ids.Contains(bb.BomberoId!.Value))
                .Select(bb => bb.BomberoId!.Value)
                .ToListAsync();
            if (yaIntegran.Count > 0)
                return YaIntegra(bomberos.Where(b => yaIntegran.Contains(b.FichaId)).Select(b => b.ApellidoYNombre));

            foreach (var id in ids)
                context.BomberosPorBrigada.Add(new BomberoBrigada { BrigadaId = brigadaId, BomberoId = id });

            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ErroresDeBase.EsValorRepetido(ex))
            {
                // Otra persona agregó a alguno de ellos entre la comprobación y el guardado.
                return YaIntegra(Array.Empty<string>());
            }
            catch (DbUpdateException ex) when (ErroresDeBase.EsReferenciaInexistente(ex))
            {
                // Otra persona borró la brigada o alguno de los bomberos entre la comprobación y el
                // guardado: se averigua cuál, con un contexto nuevo (este tiene las altas que fallaron).
                await using var otro = await _fabrica.CreateDbContextAsync();
                if (!await otro.Brigadas.AnyAsync(b => b.BrigadaId == brigadaId))
                    return NoEncontrada();
                return Problema.ReglaDeNegocio(CodigosDeBrigadas.BomberoInexistente, "Alguno de los bomberos elegidos ya no existe. Recargá la lista.");
            }

            await RegistrarAutoriaAsync($"agregó {ids.Count} integrantes a", brigadaId);

            return Resultado.Ok();
        }

        public async Task<Resultado> QuitarIntegranteAsync(int brigadaId, int bomberoId)
        {
            await using var context = await _fabrica.CreateDbContextAsync();

            var relacion = await context.BomberosPorBrigada
                .FirstOrDefaultAsync(bb => bb.BrigadaId == brigadaId && bb.BomberoId == bomberoId);
            if (relacion is null)
                return NoIntegra();

            context.BomberosPorBrigada.Remove(relacion);
            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return NoIntegra();
            }

            await RegistrarAutoriaAsync($"quitó al bombero {bomberoId} de", brigadaId);

            return Resultado.Ok();
        }

        /// <summary>
        /// Si hay otra brigada con el mismo nombre, sin distinguir mayúsculas ni espacios en los
        /// extremos.
        /// </summary>
        private static Task<bool> ExisteOtraConElNombreAsync(BomberosDbContext context, string nombre, int? idExcluido)
        {
            var nombreNormalizado = nombre.ToLower();
            return context.Brigadas.AnyAsync(b =>
                b.NombreBrigada.Trim().ToLower() == nombreNormalizado &&
                (idExcluido == null || b.BrigadaId != idExcluido));
        }

        // La tabla no tiene columna de autor: quién hizo el cambio queda en el registro.
        private async Task RegistrarAutoriaAsync(string accion, int brigadaId)
        {
            var actor = await _usuarioActual.ObtenerAsync();
            _logger.LogInformation("El usuario {Actor} {Accion} la brigada {BrigadaId}.", actor?.UsuarioId, accion, brigadaId);
        }

        private static Problema NoEncontrada() =>
            Problema.NoEncontrado(CodigosDeBrigadas.NoEncontrada, "No se encontró la brigada.");

        private static Problema EncargadoInexistente() =>
            Problema.ReglaDeNegocio(
                CodigosDeBrigadas.BomberoInexistente,
                "El encargado elegido no es un bombero cargado.",
                nameof(DatosDeBrigada.EncargadoId));

        private static Problema NombreRepetido(string nombre) =>
            Problema.Conflicto(
                CodigosDeBrigadas.NombreRepetido,
                $"Ya existe una brigada con el nombre \"{nombre}\".",
                nameof(DatosDeBrigada.Nombre));

        private static Problema YaIntegra(IEnumerable<string> nombres)
        {
            var lista = string.Join("; ", nombres);
            return Problema.Conflicto(
                CodigosDeBrigadas.YaIntegra,
                lista.Length > 0
                    ? $"Ya integran la brigada: {lista}."
                    : "Alguno de los bomberos elegidos ya integra la brigada. Recargá la lista.");
        }

        private static Problema NoIntegra() =>
            Problema.NoEncontrado(CodigosDeBrigadas.NoIntegra, "Ese bombero no integra la brigada. Recargá la lista.");
    }
}
