using Microsoft.EntityFrameworkCore;
using FireForce.Client.Helpers;
using FireForce.Shared.DTOs;
using FireForce.Shared.Enums;
using FireForce.Shared.Enums.Personal.ComisionDirectiva;
using FireForce.Data.Models.Imagenes;
using FireForce.Data;
using FireForce.Shared.Validacion;

namespace FireForce.Client.Services
{
    public interface IImagenService
    {
        Task<ImagenResultado?> ObtenerImagenAsync(int id);

        /// <summary>
        /// La foto de una persona que muestra el sitio público: un bombero del cuerpo activo o de
        /// la reserva, o un miembro activo de la comisión directiva. Cualquier otra imagen devuelve
        /// <c>null</c>.
        /// </summary>
        /// <remarks>
        /// El criterio es el de <c>ObtenerBomberosParaSitioPublicoAsync</c> y
        /// <c>ObtenerComisionParaSitioPublicoAsync</c>: si cambia ahí, tiene que cambiar acá.
        /// </remarks>
        Task<ImagenResultado?> ObtenerFotoDelSitioPublicoAsync(int id);

        Task GuardarImagenAsync(Imagen imagen);
        Task EditarImagenAsync(Imagen imagen);
        Task EliminarImagenAsync(int? id);

        /// <summary>
        /// Guarda la foto de una ficha de personal: reemplaza la que tenía o crea una nueva.
        /// </summary>
        Task GuardarFotoDeUsuarioAsync(int usuarioId, string nombreImagen, string tipoImagen, string base64);
    }

    public class ImagenService : IImagenService
    {
        private readonly BomberosDbContext _context;

        public ImagenService(BomberosDbContext context)
        {
            _context = context;
        }

        public async Task<ImagenResultado?> ObtenerImagenAsync(int id)
        {
            var imagen = await _context.Imagen.FindAsync(id);
            if (imagen == null)
                return null;

            return new ImagenResultado
            {
                Datos = imagen.DatosImagen,
                Formato = imagen.TipoImagen
            };
        }

        public async Task<ImagenResultado?> ObtenerFotoDelSitioPublicoAsync(int id)
        {
            return await _context.ImagenesBomberos
                .AsNoTracking()
                .Where(i => i.ImagenId == id)
                .Where(i =>
                    _context.Bomberos.Any(b => b.UsuarioId == i.UsuarioId
                        && (b.Estado == EstadoBombero.CuerpoActivo || b.Estado == EstadoBombero.Reserva))
                    || _context.ComisionDirectivas.Any(c => c.UsuarioId == i.UsuarioId
                        && c.Estado == EstadoComisionDirectiva.Activo))
                .Select(i => new ImagenResultado { Datos = i.DatosImagen, Formato = i.TipoImagen })
                .FirstOrDefaultAsync();
        }

        // Dentro de ImagenService:
        // NOTA: Se ha quitado la lógica de BeginTransaction y Commit/Rollback.
        public async Task GuardarImagenAsync(Imagen imagen)
        {
            // --- 1. Validación del Modelo (DataAnnotations) ---
            ValidationHelper.Validar(imagen);

            // --- 2. Manejar las relaciones ---
            switch (imagen)
            {
                case ImagenVehiculoSalida imagen_VehiculoSalida:
                    if (imagen_VehiculoSalida.VehiculoId == 0)
                        throw new ArgumentException("El ID del vehículo no puede ser cero.");

                    break;

                case ImagenPersonal imagen_Personal:
                    if (imagen_Personal.UsuarioId == 0)
                        throw new ArgumentException("La foto tiene que pertenecer a un usuario.");

                    break;

                default:
                    throw new InvalidOperationException($"Tipo de imagen '{imagen.GetType().Name}' no soportado para guardar.");
            }


            // --- 3. Añadir y Guardar ---
            _context.Imagen.Add(imagen);

            await _context.SaveChangesAsync();
        }

        public async Task EditarImagenAsync(Imagen imagen)
        {
            var imagenExistente = await _context.Imagen.FindAsync(imagen.ImagenId);

            if (imagenExistente != null)
            {
                imagenExistente.NombreImagen = imagen.NombreImagen;
                imagenExistente.DatosImagen = imagen.DatosImagen;
                imagenExistente.TipoImagen = imagen.TipoImagen;
                _context.Imagen.Update(imagenExistente);
                await _context.SaveChangesAsync();
            }
        }

        public async Task GuardarFotoDeUsuarioAsync(int usuarioId, string nombreImagen, string tipoImagen, string base64)
        {
            var existente = await _context.Imagen
                .OfType<ImagenPersonal>()
                .FirstOrDefaultAsync(i => i.UsuarioId == usuarioId);

            if (existente is null)
            {
                await GuardarImagenAsync(new ImagenPersonal
                {
                    UsuarioId = usuarioId,
                    NombreImagen = nombreImagen,
                    TipoImagen = tipoImagen,
                    Base64Imagen = base64
                });
                return;
            }

            existente.NombreImagen = nombreImagen;
            existente.TipoImagen = tipoImagen;
            existente.Base64Imagen = base64;
            await _context.SaveChangesAsync();
        }

        public async Task EliminarImagenAsync(int? id)
        {
            if (id == null || id <= 0)
            {
                // Podés loguear esto como parte de un ritual de validación fallida
                Console.WriteLine($"[❌] ID inválido para eliminación: {id}");
            }

            try
            {
                var imagen = await _context.Imagen.FindAsync(id);

                if (imagen == null)
                {
                    Console.WriteLine($"[⚠️] No se encontró imagen con ID: {id}");
                }

                _context.Imagen.Remove(imagen);
                await _context.SaveChangesAsync();

                Console.WriteLine($"[✅] Imagen con ID {id} eliminada correctamente.");
            }
            catch (Exception ex)
            {
                // Ideal para logging con timestamp, emoji y separador de lore
                Console.WriteLine($"[🔥] Error al eliminar imagen con ID {id}: {ex.Message}");
            }
        }
    }
}
