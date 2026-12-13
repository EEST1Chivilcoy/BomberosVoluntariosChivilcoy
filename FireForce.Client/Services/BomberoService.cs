using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using FireForce.Data.Models.Fichas;
using FireForce.Data;

namespace FireForce.Client.Services
{
    /// <summary>
    /// Lo que queda del servicio anterior de bomberos: los métodos que usan otros módulos
    /// (sección 4.2 del plan), con el contexto scoped y el seguimiento de entidades del que
    /// dependen. Se borra en la tanda 5. Las listas de Personal usan <c>IPersonalService</c> y
    /// la página pública, <c>ISitioPublicoService</c>.
    /// </summary>
    public interface IBomberoService
    {
        Task<List<Bombero>> ObtenerTodosLosBomberosAsync(
            bool ConImagenes = false,
            bool ConTodasLasDemasRelaciones = false,
            params Expression<Func<Bombero, object>>[] includes);
        Task<Bombero> ObtenerBomberoPorIdAsync(int id, bool asnotracking = false, bool conRelaciones = true);
        Task<Bombero> ObtenerBomberoObjetoPorLegajoAsync(int numeroLegajo);
    }

    public class BomberoService : IBomberoService
    {
        private readonly BomberosDbContext _context;

        public BomberoService(BomberosDbContext context)
        {
            _context = context;
        }

        public async Task<Bombero> ObtenerBomberoPorIdAsync(int id, bool asNoTracking = false, bool conRelaciones = true)
        {
            IQueryable<Bombero> query = _context.Bomberos;

            if (conRelaciones)
            {
                query = query
                    .Include(b => b.Usuario.Imagen)
                    .Include(b => b.Brigadas)
                    .Include(b => b.VehiculosEncargado)
                    .Include(b => b.Dependencias)
                    .Include(b => b.Usuario.Contacto);
            }

            if (asNoTracking)
            {
                query = query.AsNoTracking();
            }

            var bombero = await query.FirstOrDefaultAsync(b => b.FichaId == id);

            if (bombero is null)
            {
                throw new KeyNotFoundException($"No se encontró un bombero con el ID {id}.");
            }

            return bombero;
        }

        public async Task<List<Bombero>> ObtenerTodosLosBomberosAsync(
            bool ConImagenes = false,
            bool ConTodasLasDemasRelaciones = false,
            params Expression<Func<Bombero, object>>[] includes)
        {
            IQueryable<Bombero> query = _context.Bomberos.AsQueryable();

            // Si no se pide nada, traemos solo los bomberos pelados
            if (!ConImagenes && !ConTodasLasDemasRelaciones && includes.Length == 0)
            {
                return await query
                    .AsNoTracking()
                    .ToListAsync();
            }

            // Carga condicional de relaciones
            if (ConImagenes)
            {
                query = query.Include(b => b.Usuario.Imagen);
            }

            if (ConTodasLasDemasRelaciones)
            {
                query = query
                    .Include(b => b.Brigadas)
                    .Include(b => b.VehiculosEncargado)
                    .Include(b => b.Dependencias)
                    .Include(b => b.Salidas)
                    .Include(b => b.Handie)
                    .Include(b => b.Ascensos)
                    .Include(b => b.DestinoMaterial)
                    .Include(b => b.SancionesRecibidas)
                    .Include(b => b.Licencias);
            }

            foreach (var include in includes)
            {
                query = query.Include(include);
            }

            return await query
                .AsNoTracking()
                .ToListAsync();
        }


        public async Task<Bombero> ObtenerBomberoObjetoPorLegajoAsync(int numeroLegajo)
        {
            var bombero = await _context.Bomberos
                .FirstOrDefaultAsync(b => b.NumeroLegajo == numeroLegajo);

            return bombero;
        }
    }
}
