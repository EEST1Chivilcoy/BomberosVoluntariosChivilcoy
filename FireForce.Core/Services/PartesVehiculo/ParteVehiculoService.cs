using FireForce.Data;
using FireForce.Data.Models.Otros.Partes;
using FireForce.Shared.DTOs.PartesVehiculo;
using FireForce.Shared.Enums.Discriminadores;
using FireForce.Shared.Extensions;
using FireForce.Shared.Resultados;
using FireForce.Shared.Services;
using FireForce.Shared.Validacion;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace FireForce.Core.Services.PartesVehiculo
{
    /// <inheritdoc cref="IParteVehiculoService"/>
    public class ParteVehiculoService : IParteVehiculoService
    {
        private const string CodigoNoEncontrada = "partes-vehiculo.no-encontrada";
        private const string CodigoNombreRepetido = "partes-vehiculo.nombre-repetido";

        private readonly IDbContextFactory<BomberosDbContext> _fabrica;

        public ParteVehiculoService(IDbContextFactory<BomberosDbContext> fabrica)
        {
            _fabrica = fabrica;
        }

        public async Task<IReadOnlyList<ParteVehiculoParaLista>> ObtenerTodasAsync()
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            return await context.PartesVehiculo
                .AsNoTracking()
                .OrderBy(pv => pv.Nombre)
                .Select(pv => new ParteVehiculoParaLista(pv.Id, pv.Nombre, pv.Tipo))
                .ToListAsync();
        }

        public async Task<Resultado<DatosDeParteVehiculo>> ObtenerParaEditarAsync(int id)
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            var datos = await context.PartesVehiculo
                .AsNoTracking()
                .Where(pv => pv.Id == id)
                .Select(pv => new DatosDeParteVehiculo { Nombre = pv.Nombre, Categoria = pv.Tipo })
                .FirstOrDefaultAsync();

            if (datos is null)
                return NoEncontrada();

            return Resultado.ConValor(datos);
        }

        public async Task<Resultado<int>> AgregarAsync(DatosDeParteVehiculo datos)
        {
            ArgumentNullException.ThrowIfNull(datos);

            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            var nombre = datos.Nombre!.Trim();
            var categoria = datos.Categoria!.Value;

            await using var context = await _fabrica.CreateDbContextAsync();

            if (await ExisteOtraIgualAsync(context, nombre, categoria, idExcluido: null))
                return NombreRepetido(nombre, categoria);

            var parte = new ParteVehiculo { Nombre = nombre, Tipo = categoria };
            context.PartesVehiculo.Add(parte);

            if (!await GuardarAsync(context))
                return NombreRepetido(nombre, categoria);

            return Resultado.ConValor(parte.Id);
        }

        public async Task<Resultado> EditarAsync(int id, DatosDeParteVehiculo datos)
        {
            ArgumentNullException.ThrowIfNull(datos);

            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            var nombre = datos.Nombre!.Trim();
            var categoria = datos.Categoria!.Value;

            await using var context = await _fabrica.CreateDbContextAsync();

            var parte = await context.PartesVehiculo.FirstOrDefaultAsync(pv => pv.Id == id);
            if (parte is null)
                return NoEncontrada();

            if (await ExisteOtraIgualAsync(context, nombre, categoria, idExcluido: id))
                return NombreRepetido(nombre, categoria);

            parte.Nombre = nombre;
            parte.Tipo = categoria;

            if (!await GuardarAsync(context))
                return NombreRepetido(nombre, categoria);

            return Resultado.Ok();
        }

        /// <summary>
        /// Si hay otra parte con el mismo nombre (sin distinguir mayúsculas ni espacios en los
        /// extremos) y la misma categoría.
        /// </summary>
        private static Task<bool> ExisteOtraIgualAsync(BomberosDbContext context, string nombre, CategoriaParteVehiculo categoria, int? idExcluido)
        {
            var nombreNormalizado = nombre.ToLower();
            return context.PartesVehiculo.AnyAsync(pv =>
                pv.Tipo == categoria &&
                pv.Nombre.Trim().ToLower() == nombreNormalizado &&
                (idExcluido == null || pv.Id != idExcluido));
        }

        /// <summary>
        /// Guarda los cambios. Devuelve <c>false</c> si el índice único de nombre y categoría
        /// rechazó el guardado: otra operación cargó la misma parte entre la comprobación y el
        /// guardado.
        /// </summary>
        private static async Task<bool> GuardarAsync(BomberosDbContext context)
        {
            try
            {
                await context.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateException ex) when (ex.InnerException is MySqlException { ErrorCode: MySqlErrorCode.DuplicateKeyEntry })
            {
                return false;
            }
        }

        private static Problema NoEncontrada() =>
            Problema.NoEncontrado(CodigoNoEncontrada, "No se encontró la parte del vehículo.");

        private static Problema NombreRepetido(string nombre, CategoriaParteVehiculo categoria) =>
            Problema.Conflicto(
                CodigoNombreRepetido,
                $"Ya existe una parte de {categoria.GetDisplayName().ToLower()} con el nombre \"{nombre}\".",
                nameof(DatosDeParteVehiculo.Nombre));
    }
}
