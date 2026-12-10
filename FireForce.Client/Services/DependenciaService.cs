using Microsoft.EntityFrameworkCore;
using FireForce.Data.Models.Grupos.Dependencias;
using FireForce.Data.Models.Fichas;
using FireForce.Data;

namespace FireForce.Client.Services
{
    public interface IDependenciaService
    {
        Task<List<Dependencia>> ObtenerTodasLasDependenciasAsync();
        Task<Dependencia?> ObtenerDependenciaPorIdAsync(int id);
        Task<List<Bombero?>> ObtenerBomberosDeDependenciaAsync(int dependenciaId);
        Task AgregarDependenciaAsync(Dependencia dependencia);
        Task EditarDependenciaAsync(Dependencia dependencia);
        Task EliminarDependenciaAsync(int id);
        Task AgregarBomberoADependenciaAsync(int dependenciaId, int bomberoId);
        Task QuitarBomberoDeDependenciaAsync(int dependenciaId, int bomberoId);
        Task<bool> ComprobarBomberoEnDependenciaAsync(int dependenciaId, int bomberoId);
        Task<int?> ObtenerEncargadoDeDependenciaIdAsync(int dependenciaId);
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

        public async Task AgregarDependenciaAsync(Dependencia dependencia)
        {
            _context.Dependencias.Add(dependencia);
            await _context.SaveChangesAsync();
        }

        public async Task EditarDependenciaAsync(Dependencia dependencia)
        {
            var dependenciaExistente = await _context.Dependencias
                .Include(d => d.Bomberos)
                .SingleOrDefaultAsync(d => d.DependenciaId == dependencia.DependenciaId);

            if (dependenciaExistente != null)
            {
                dependenciaExistente.NombreDependencia = dependencia.NombreDependencia;
                dependenciaExistente.Encargado = dependencia.Encargado;
                dependenciaExistente.Bomberos.RemoveAll(b => b.BomberoId == dependencia.Encargado.FichaId);

                await _context.SaveChangesAsync();
            }
        }

        public async Task EliminarDependenciaAsync(int id)
        {
            var dependencia = await _context.Dependencias.FindAsync(id);
            if (dependencia != null)
            {
                // Los incidentes y las tareas conservan su dependencia: se avisa con un mensaje
                // claro en lugar de dejar que la base rechace el borrado.
                var tieneIncidentes = await _context.IncidentesDependencias.AnyAsync(i => i.DependenciaId == id)
                    || await _context.Tareas.AnyAsync(t => t.DependenciaId == id);

                if (tieneIncidentes)
                {
                    throw new InvalidOperationException(
                        "La dependencia tiene incidentes o tareas registrados y no se puede eliminar.");
                }

                _context.Dependencias.Remove(dependencia);

                try
                {
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateException)
                {
                    // El contexto se comparte con el resto de la pestaña: si el borrado quedara
                    // pendiente, cada guardado posterior volvería a intentarlo y a fallar.
                    _context.Entry(dependencia).State = EntityState.Unchanged;
                    throw new InvalidOperationException(
                        "La dependencia está en uso en otros registros y no se puede eliminar.");
                }
            }
        }

        public async Task<List<Bombero?>> ObtenerBomberosDeDependenciaAsync(int dependenciaId)
        {
            var dependencia = await _context.Dependencias
                .Include(d => d.Bomberos) // Aquí Bomberos es de tipo List<BomberoDependencia>
                .FirstOrDefaultAsync(d => d.DependenciaId == dependenciaId);

            var todosBomberos = await _context.Bomberos.ToListAsync();

            List<Bombero?> bomberos = new List<Bombero?>();

            foreach (var bd in dependencia?.Bomberos ?? new List<BomberoDependencia>())
            {
                var bombero = todosBomberos.FirstOrDefault(b => b.FichaId == bd.BomberoId);
                if (bombero != null)
                {
                    bomberos.Add(bombero);
                }
            }

            return bomberos;
        }

        public async Task AgregarBomberoADependenciaAsync(int dependenciaId, int bomberoId)
        {
            // Verificar si la dependencia existe
            var dependencia = await _context.Dependencias
                .FirstOrDefaultAsync(d => d.DependenciaId == dependenciaId);
            if (dependencia == null)
                throw new Exception("Dependencia no encontrada");

            // Verificar si el bombero existe
            var bombero = await _context.Bomberos
                .FirstOrDefaultAsync(b => b.FichaId == bomberoId);
            if (bombero == null)
                throw new Exception("Bombero no encontrado");

            // Verificar si ya existe la relación
            var existeRelacion = await _context.Set<BomberoDependencia>()
                .AnyAsync(bd => bd.DependenciaId == dependenciaId && bd.BomberoId == bomberoId);

            if (existeRelacion)
                throw new Exception("El bombero ya pertenece a la dependencia");

            // Crear la relación y guardarla
            var relacion = new BomberoDependencia
            {
                DependenciaId = dependenciaId,
                Dependencia = dependencia,
                BomberoId = bomberoId,
                Bombero = bombero
            };

            _context.Set<BomberoDependencia>().Add(relacion);
            await _context.SaveChangesAsync();
        }

        public async Task QuitarBomberoDeDependenciaAsync(int dependenciaId, int bomberoId)
        {
            // Verificar si la relación existe
            var relacion = await _context.Set<BomberoDependencia>()
                .FirstOrDefaultAsync(bd => bd.DependenciaId == dependenciaId && bd.BomberoId == bomberoId);

            if (relacion == null)
                throw new Exception("La relación entre el bombero y la dependencia no existe");

            // Eliminar la relación
            _context.Set<BomberoDependencia>().Remove(relacion);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> ComprobarBomberoEnDependenciaAsync(int dependenciaId, int bomberoId)
        {
            return await _context.Set<BomberoDependencia>()
                .AnyAsync(bd => bd.DependenciaId == dependenciaId && bd.BomberoId == bomberoId);
        }

        public async Task<int?> ObtenerEncargadoDeDependenciaIdAsync(int dependenciaId)
        {
            return await _context.Dependencias
                .AsNoTracking()
                .Where(x => x.DependenciaId == dependenciaId)
                .Select(x => x.EncargadoId)                
                .FirstOrDefaultAsync();
        }
    }
}
