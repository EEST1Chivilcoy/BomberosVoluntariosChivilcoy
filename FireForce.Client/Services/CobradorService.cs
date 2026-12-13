using Microsoft.EntityFrameworkCore;
using FireForce.Data.Models.Fichas;
using FireForce.Data;

namespace FireForce.Client.Services
{
    /// <summary>
    /// Lo que queda del servicio anterior de cobradores: los métodos que usan Pagos (sección 4.2 del
    /// plan). Se borra en la tanda 5. La lista de Personal usa <c>IPersonalService</c>.
    /// </summary>
    public interface ICobradorService
    {
        Task<List<Cobrador>> ObtenerTodosLosCobradoresAsync(bool ConImagenes = false);
        Task<Cobrador> ObtenerCobradorPorIdAsync(int id, bool asnotracking = false, bool conRelaciones = true);
    }

    public class CobradorService : ICobradorService
    {
        private readonly BomberosDbContext _context;

        public CobradorService(BomberosDbContext context)
        {
            _context = context;
        }

        public async Task<List<Cobrador>> ObtenerTodosLosCobradoresAsync(bool ConImagenes = false)
        {
            IQueryable<Cobrador> query = _context.Cobradores;

            if (ConImagenes)
            {
                query = query.Include(c => c.Usuario.Imagen);
            }

            return await query
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<Cobrador> ObtenerCobradorPorIdAsync(int id, bool asnotracking = false, bool conRelaciones = true)
        {
            IQueryable<Cobrador> query = _context.Cobradores;

            if (conRelaciones)
            {
                query = query
                    .Include(c => c.Usuario.Imagen)
                    .Include(c => c.Usuario.Contacto);
            }

            if (asnotracking)
            {
                query = query.AsNoTracking();
            }

            var cobrador = await query.FirstOrDefaultAsync(c => c.FichaId == id);

            if (cobrador == null)
            {
                throw new KeyNotFoundException("No se encontró un cobrador con el ID proporcionado.");
            }

            return cobrador;
        }
    }
}
