using Microsoft.EntityFrameworkCore;
using FireForce.Shared.Enums;
using FireForce.Data.Models.Vehiculos.Flota;
using FireForce.Data;

namespace FireForce.Client.Services
{
    /// <summary>
    /// Servicio anterior de vehículos. Solo quedan los tres métodos de lectura que usan Salidas y
    /// Equipos autónomos, que devuelven entidades del contexto compartido del circuito. Se borra en
    /// la tanda de cierre; lo demás está en <c>IVehiculoService</c>.
    /// </summary>
    public interface IVehiculoSalidaService
    {
        Task<List<VehiculoSalida>> ObtenerTodosLosVehiculosSalidasAsync();
        Task<List<VehiculoSalida>> ObtenerVehiculosSalidasPorEstadoAsync(TipoEstadoMovil estado);
        Task<VehiculoSalida?> ObtenerVehiculoSalidaPorIdAsync(int id, bool asnotracking = true);
    }

    public class VehiculoSalidaService : IVehiculoSalidaService
    {
        private readonly BomberosDbContext _context;

        public VehiculoSalidaService(BomberosDbContext context)
        {
            _context = context;
        }

        public async Task<List<VehiculoSalida>> ObtenerTodosLosVehiculosSalidasAsync()
        {
            return await _context.VehiculoSalidas.AsNoTracking().
                ToListAsync();
        }

        public async Task<List<VehiculoSalida>> ObtenerVehiculosSalidasPorEstadoAsync(TipoEstadoMovil estado)
        {
            return await _context.VehiculoSalidas
                .Where(v => v.Estado == estado)
                .Include(v => v.Encargado)
                .Include(v => v.Imagen)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<VehiculoSalida?> ObtenerVehiculoSalidaPorIdAsync(int id, bool asnotracking = true)
        {
            if (asnotracking)
            {
                return await _context.VehiculoSalidas
                    .Include(v => v.Encargado)
                    .Include(v => v.Imagen)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(v => v.VehiculoId == id);
            }
            else
            {
                return await _context.VehiculoSalidas
                .Include(v => v.Encargado)
                .Include(v => v.Imagen)
                .FirstOrDefaultAsync(v => v.VehiculoId == id);
            }
        }
    }
}
