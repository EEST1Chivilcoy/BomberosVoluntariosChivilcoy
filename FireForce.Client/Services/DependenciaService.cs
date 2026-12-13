using Microsoft.EntityFrameworkCore;
using FireForce.Data.Models.Grupos.Dependencias;
using FireForce.Data;

namespace FireForce.Client.Services
{
    /// <summary>
    /// Servicio anterior de dependencias. Solo quedan los dos métodos que usa Equipos autónomos,
    /// que dependen del contexto compartido del circuito (devuelven entidades con seguimiento). Se
    /// borra en la tanda de cierre; lo demás está en <c>IDependenciaAbmService</c>.
    /// </summary>
    public interface IDependenciaService
    {
        Task<List<Dependencia>> ObtenerTodasLasDependenciasAsync();
        Task<Dependencia?> ObtenerDependenciaPorIdAsync(int id);
    }

    public class DependenciaService : IDependenciaService
    {
        private readonly BomberosDbContext _context;

        public DependenciaService(BomberosDbContext context)
        {
            _context = context;
        }

        public async Task<List<Dependencia>> ObtenerTodasLasDependenciasAsync()
        {
            return await _context.Dependencias.Include(d => d.Encargado).ToListAsync();
        }

        public async Task<Dependencia?> ObtenerDependenciaPorIdAsync(int id)
        {
            // Con Include: los llamadores leen el Encargado (edición de la
            // dependencia). FindAsync solo lo traía si el contexto ya lo
            // tenía trackeado.
            return await _context.Dependencias
                .Include(d => d.Encargado)
                .FirstOrDefaultAsync(d => d.DependenciaId == id);
        }
    }
}
