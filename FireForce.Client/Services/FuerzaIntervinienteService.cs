using Microsoft.EntityFrameworkCore;
using FireForce.Data.Models.Grupos.FuerzasIntervinientes;
using FireForce.Data;

namespace FireForce.Client.Services
{
    /// <summary>
    /// Forma anterior del servicio de Fuerzas intervinientes. Queda solo el método que usan los
    /// formularios de Salidas, congelado hasta la tanda de cierre (sección 4.2 del plan). El
    /// alta, la edición y la baja están en <c>IFuerzaService</c> (<c>FireForce.Shared.Services</c>).
    /// </summary>
    public interface IFuerzaIntervinienteService
    {
        Task<List<FuerzaInterviniente>> ObtenerTodasLasFuerzasAsync();
    }

    public class FuerzaIntervinienteService : IFuerzaIntervinienteService
    {
        private readonly BomberosDbContext _context;

        public FuerzaIntervinienteService(BomberosDbContext context)
        {
            _context = context;
        }

        public async Task<List<FuerzaInterviniente>> ObtenerTodasLasFuerzasAsync()
        {
            return await _context.Fuerzas
                .OrderBy(f => f.NombreFuerza) // Ordena por nombre
                .AsNoTracking() // Evita el seguimiento de EF Core
                .ToListAsync();
        }
    }
}
