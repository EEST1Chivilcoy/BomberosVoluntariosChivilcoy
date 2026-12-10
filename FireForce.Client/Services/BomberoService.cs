using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using FireForce.Data.Models.Fichas.Componentes;
using FireForce.Client.Helpers;
using FireForce.Shared.Enums;
using FireForce.Data.Models.Imagenes;
using FireForce.Data.Models.Fichas.Componentes;
using FireForce.Data.Models.Fichas;
using FireForce.Data;

namespace FireForce.Client.Services
{
    /// <summary>
    /// Lo único de un bombero que muestra el sitio público. No incluye ningún dato personal más
    /// que el nombre, ni la foto en sí: solo su identificador.
    /// </summary>
    public record BomberoPublico(
        string Nombre, string Apellido, EscalafonJerarquico Grado, EstadoBombero Estado,
        DateTime? FechaAceptacion, int? ImagenId);

    public interface IBomberoService
    {
        /// <summary>
        /// Bomberos del cuerpo activo y de la reserva, para la página pública "Cuerpo activo".
        /// La página la abre cualquiera sin sesión: se trae solo lo que se muestra y se filtra
        /// en la base, sin cargar las fichas completas ni las fotos.
        /// </summary>
        Task<List<BomberoPublico>> ObtenerBomberosParaSitioPublicoAsync();
        Task<bool> BorrarBombero(Bombero bombero);
        Task<Sancion> SancionarBombero(Sancion sancion);
        Task<bool> CambiarEstado(int id, EstadoBombero estado);
        Task<AscensoBombero> AscenderBombero(AscensoBombero ascenso);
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
        private readonly IImagenService _imagenService;

        public BomberoService(BomberosDbContext context, IImagenService imagenService)
        {
            _context = context;
            _imagenService = imagenService;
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

        public async Task<bool> CambiarEstado(int id, EstadoBombero estado)
        {
            Bombero? BomberoE = await _context.Bomberos.SingleOrDefaultAsync(b => b.FichaId == id);

            if (BomberoE == null)
            {
                return false;
            }

            BomberoE.Estado = estado;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> BorrarBombero(Bombero bombero)
        {
            if (bombero == null)
            {
                Console.WriteLine("ERROR: Bombero no puede ser nulo.");
                return false;
            }

            try
            {
                _context.Bomberos.Remove(bombero);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateException ex)
            {
                // Manejo de excepción específico para errores de la base de datos
                Console.WriteLine($"ERROR: Error al eliminar el bombero. {ex.Message}");
                return false;
            }
            catch (Exception ex)
            {
                // Manejo de excepción genérico
                Console.WriteLine($"ERROR: Ocurrió un error inesperado. {ex.Message}");
                return false;
            }
        }

        public async Task<Sancion> SancionarBombero(Sancion sancion)
        {
            Bombero? BomberoSancionado = await _context.Bomberos.Where(b => b.NumeroLegajo == sancion.PersonalSancionado.NumeroLegajo).SingleOrDefaultAsync();

            if (BomberoSancionado == null)
            {
                throw new InvalidOperationException("No se pudieron encontrar los bomberos.");
            }

            sancion.PersonalSancionado = BomberoSancionado;

            _context.Sanciones.Add(sancion);
            await _context.SaveChangesAsync();
            return sancion;
        }

        public async Task<AscensoBombero> AscenderBombero(AscensoBombero ascenso)
        {
            Bombero? BomberoAfectado = await _context.Bomberos.Where(b => b.NumeroLegajo == ascenso.PersonalAfectado.NumeroLegajo).SingleOrDefaultAsync();

            if (BomberoAfectado == null)
            {
                throw new InvalidOperationException("No se pudo encontrar el BomberoAfectado.");
            }
            BomberoAfectado.Grado = ascenso.GradoAscenso;
            ascenso.PersonalAfectado = BomberoAfectado;
            _context.AscensoBomberos.Add(ascenso);
            await _context.SaveChangesAsync();
            return ascenso;
        }

        public async Task<List<BomberoPublico>> ObtenerBomberosParaSitioPublicoAsync()
        {
            return await _context.Bomberos
                .AsNoTracking()
                .Where(b => b.Estado == EstadoBombero.CuerpoActivo || b.Estado == EstadoBombero.Reserva)
                .Select(b => new BomberoPublico(
                    b.Usuario.Nombre, b.Usuario.Apellido, b.Grado, b.Estado, b.FechaAceptacion,
                    b.Usuario.Imagen != null ? b.Usuario.Imagen.ImagenId : (int?)null))
                .ToListAsync();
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
