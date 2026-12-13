using FireForce.Data;
using FireForce.Shared.DTOs.Selectores;
using FireForce.Shared.Services;
using Microsoft.EntityFrameworkCore;

namespace FireForce.Core.Services.Selectores
{
    /// <inheritdoc cref="ISelectorService"/>
    public class SelectorService : ISelectorService
    {
        private readonly IDbContextFactory<BomberosDbContext> _fabrica;

        public SelectorService(IDbContextFactory<BomberosDbContext> fabrica)
        {
            _fabrica = fabrica;
        }

        public async Task<IReadOnlyList<BomberoParaSelector>> ObtenerBomberosAsync()
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            return await context.Bomberos
                .AsNoTracking()
                .OrderBy(b => b.Usuario.Apellido)
                .ThenBy(b => b.Usuario.Nombre)
                .Select(b => new BomberoParaSelector(
                    b.FichaId,
                    b.NumeroLegajo,
                    b.Usuario.Nombre,
                    b.Usuario.Apellido,
                    b.Grado,
                    b.Estado))
                .ToListAsync();
        }

        public async Task<IReadOnlyList<MovilParaSelector>> ObtenerMovilesAsync()
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            return await context.VehiculoSalidas
                .AsNoTracking()
                .OrderBy(v => v.NumeroMovil)
                .Select(v => new MovilParaSelector(
                    v.VehiculoId,
                    v.NumeroMovil ?? string.Empty,
                    v.Discriminador,
                    v.Estado))
                .ToListAsync();
        }

        public async Task<IReadOnlyList<DependenciaParaSelector>> ObtenerDependenciasAsync()
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            return await context.Dependencias
                .AsNoTracking()
                .OrderBy(d => d.NombreDependencia)
                .Select(d => new DependenciaParaSelector(d.DependenciaId, d.NombreDependencia))
                .ToListAsync();
        }
    }
}
