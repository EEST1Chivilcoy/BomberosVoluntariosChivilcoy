using Microsoft.EntityFrameworkCore;
using FireForce.Data.Models.Fichas.Componentes;
using FireForce.Client.Helpers;
using FireForce.Data.Models.Fichas;
using FireForce.Data.Models.Imagenes;
using FireForce.Data;

namespace FireForce.Client.Services
{
    public interface ICobradorService
    {
        Task<List<Cobrador>> ObtenerTodosLosCobradoresAsync(bool ConImagenes = false);
        Task<Cobrador> ObtenerCobradorPorIdAsync(int id, bool asnotracking = false, bool conRelaciones = true);
    }

    public class CobradorService : ICobradorService
    {
        private readonly BomberosDbContext _context;
        private readonly IImagenService _imagenService;

        public CobradorService(BomberosDbContext context, IImagenService imagenService)
        {
            _context = context;
            _imagenService = imagenService;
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
