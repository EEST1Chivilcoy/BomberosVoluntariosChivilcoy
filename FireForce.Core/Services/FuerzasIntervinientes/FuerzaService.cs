using FireForce.Core.Services.Comun;
using FireForce.Data;
using FireForce.Data.Models.Grupos.FuerzasIntervinientes;
using FireForce.Shared.DTOs.Fuerzas;
using FireForce.Shared.Resultados;
using FireForce.Shared.Services;
using FireForce.Shared.Validacion;
using Microsoft.EntityFrameworkCore;

namespace FireForce.Core.Services.FuerzasIntervinientes
{
    /// <inheritdoc cref="IFuerzaService"/>
    /// <remarks>
    /// El nombre no tiene índice único ni es obligatorio en la base hasta la tanda de esquema: la
    /// regla vive solo en este servicio. Por eso dos altas simultáneas con el mismo nombre pueden
    /// pasar las dos.
    /// </remarks>
    public class FuerzaService : IFuerzaService
    {
        private readonly IDbContextFactory<BomberosDbContext> _fabrica;
        private readonly IUsuarioActual _usuarioActual;
        private readonly ILogger<FuerzaService> _logger;

        public FuerzaService(IDbContextFactory<BomberosDbContext> fabrica, IUsuarioActual usuarioActual, ILogger<FuerzaService> logger)
        {
            _fabrica = fabrica;
            _usuarioActual = usuarioActual;
            _logger = logger;
        }

        public async Task<IReadOnlyList<FuerzaParaLista>> ObtenerTodasAsync()
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            return await context.Fuerzas
                .AsNoTracking()
                .OrderBy(f => f.NombreFuerza)
                .Select(f => new FuerzaParaLista(f.Id, f.NombreFuerza ?? string.Empty))
                .ToListAsync();
        }

        public async Task<Resultado<DatosDeFuerza>> ObtenerParaEditarAsync(int id)
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            var datos = await context.Fuerzas
                .AsNoTracking()
                .Where(f => f.Id == id)
                .Select(f => new DatosDeFuerza { Nombre = f.NombreFuerza })
                .FirstOrDefaultAsync();

            if (datos is null)
                return NoEncontrada();

            return Resultado.ConValor(datos);
        }

        public async Task<Resultado<int>> AgregarAsync(DatosDeFuerza datos)
        {
            ArgumentNullException.ThrowIfNull(datos);

            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            var nombre = datos.Nombre!.Trim();

            await using var context = await _fabrica.CreateDbContextAsync();

            if (await ExisteOtraConElNombreAsync(context, nombre, idExcluido: null))
                return NombreRepetido(nombre);

            var fuerza = new FuerzaInterviniente { NombreFuerza = nombre };
            context.Fuerzas.Add(fuerza);
            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ErroresDeBase.EsValorRepetido(ex))
            {
                // Otra persona guardó el mismo nombre entre la comprobación y el guardado.
                return NombreRepetido(nombre);
            }

            await RegistrarAutoriaAsync("dio de alta", fuerza.Id);

            return Resultado.ConValor(fuerza.Id);
        }

        public async Task<Resultado> EditarAsync(int id, DatosDeFuerza datos)
        {
            ArgumentNullException.ThrowIfNull(datos);

            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            var nombre = datos.Nombre!.Trim();

            await using var context = await _fabrica.CreateDbContextAsync();

            var fuerza = await context.Fuerzas.FirstOrDefaultAsync(f => f.Id == id);
            if (fuerza is null)
                return NoEncontrada();

            if (await ExisteOtraConElNombreAsync(context, nombre, idExcluido: id))
                return NombreRepetido(nombre);

            fuerza.NombreFuerza = nombre;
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

            var fuerza = await context.Fuerzas.FirstOrDefaultAsync(f => f.Id == id);
            if (fuerza is null)
                return NoEncontrada();

            if (await context.FuerzasIntervinientesPorSalida.AnyAsync(fs => fs.FuerzaIntervinienteId == id))
                return EnUso(fuerza.NombreFuerza);

            context.Fuerzas.Remove(fuerza);
            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                // Otra persona la borró entre la lectura y el borrado.
                return NoEncontrada();
            }
            catch (DbUpdateException ex) when (ErroresDeBase.EsRegistroEnUso(ex))
            {
                // Otra persona la cargó en una salida entre la comprobación y el borrado.
                return EnUso(fuerza.NombreFuerza);
            }

            await RegistrarAutoriaAsync("borró", id);

            return Resultado.Ok();
        }

        /// <summary>
        /// Si hay otra fuerza con el mismo nombre, sin distinguir mayúsculas ni espacios en los
        /// extremos.
        /// </summary>
        private static Task<bool> ExisteOtraConElNombreAsync(BomberosDbContext context, string nombre, int? idExcluido)
        {
            var nombreNormalizado = nombre.ToLower();
            return context.Fuerzas.AnyAsync(f =>
                f.NombreFuerza != null &&
                f.NombreFuerza.Trim().ToLower() == nombreNormalizado &&
                (idExcluido == null || f.Id != idExcluido));
        }

        // La entidad no tiene columna de autor: quién hizo el cambio queda en el registro.
        private async Task RegistrarAutoriaAsync(string accion, int fuerzaId)
        {
            var actor = await _usuarioActual.ObtenerAsync();
            _logger.LogInformation("El usuario {Actor} {Accion} la fuerza interviniente {FuerzaId}.", actor?.UsuarioId, accion, fuerzaId);
        }

        private static Problema NoEncontrada() =>
            Problema.NoEncontrado(CodigosDeFuerzas.NoEncontrada, "No se encontró la fuerza interviniente.");

        private static Problema NombreRepetido(string nombre) =>
            Problema.Conflicto(
                CodigosDeFuerzas.NombreRepetido,
                $"Ya existe una fuerza con el nombre \"{nombre}\".",
                nameof(DatosDeFuerza.Nombre));

        private static Problema EnUso(string? nombre) =>
            Problema.Conflicto(
                CodigosDeFuerzas.EnUso,
                $"No se puede borrar la fuerza \"{nombre}\": figura en al menos una salida.");
    }
}
