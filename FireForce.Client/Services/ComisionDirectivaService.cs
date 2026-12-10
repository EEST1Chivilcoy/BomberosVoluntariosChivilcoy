using Microsoft.EntityFrameworkCore;
using FireForce.Data.Models.Fichas.Componentes;
using FireForce.Client.Helpers;
using FireForce.Shared.Enums.Personal.ComisionDirectiva;
using FireForce.Data.Models.Imagenes;
using FireForce.Data.Models.Fichas;
using FireForce.Data;

namespace FireForce.Client.Services
{
    public interface IComisionDirectivaService
    {
        Task<List<ComisionDirectiva>> ObtenerTodosLosMiembrosDeComisionDirectivaAsync(bool ConImagenes = false);
        Task<ComisionDirectiva> ObtenerMiembroComisionDirectivaPorIdAsync(int id, bool asnotracking = false, bool conRelaciones = false);
        Task<bool> CambiarEstado(int id, EstadoComisionDirectiva estado);
    }

    public class ComisionDirectivaService : IComisionDirectivaService
    {
        private readonly BomberosDbContext _context;
        private readonly IImagenService _imagenService;

        public ComisionDirectivaService(BomberosDbContext context, IImagenService imagenService)
        {
            _context = context;
            _imagenService = imagenService;
        }

        public async Task<List<ComisionDirectiva>> ObtenerTodosLosMiembrosDeComisionDirectivaAsync(bool ConImagenes = false)
        {
            IQueryable<ComisionDirectiva> query = _context.ComisionDirectivas;

            if (ConImagenes)
            {
                query = query.Include(c => c.Usuario.Imagen);
            }

            return await query
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<bool> CambiarEstado(int id, EstadoComisionDirectiva estado)
        {
            var miembro = await _context.ComisionDirectivas.FindAsync(id);

            if (miembro == null)
            {
                throw new KeyNotFoundException($"No se encontró un miembro de comisión directiva con el ID {id}.");
            }

            miembro.Estado = estado;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<ComisionDirectiva> ObtenerMiembroComisionDirectivaPorIdAsync(int id, bool asnotracking = false, bool conRelaciones = false)
        {
            IQueryable<ComisionDirectiva> query = _context.ComisionDirectivas;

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

            var miembro = await query.FirstOrDefaultAsync(c => c.FichaId == id);

            if (miembro is null)
            {
                throw new KeyNotFoundException($"No se encontró un miembro de comisión directiva con el ID {id}.");
            }

            return miembro;
        }
    }
}