using System.ComponentModel.DataAnnotations;
using FireForce.Data;
using FireForce.Data.Models.Imagenes;
using FireForce.Shared.DTOs;
using FireForce.Shared.Enums;
using FireForce.Shared.Enums.Personal.ComisionDirectiva;
using FireForce.Shared.Services;
using Microsoft.EntityFrameworkCore;

namespace FireForce.Core.Services.Imagenes
{
    /// <inheritdoc cref="IImagenService"/>
    public class ImagenService : IImagenService
    {
        private readonly IDbContextFactory<BomberosDbContext> _fabrica;

        public ImagenService(IDbContextFactory<BomberosDbContext> fabrica)
        {
            _fabrica = fabrica;
        }

        public async Task<ImagenResultado?> ObtenerImagenAsync(int id)
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            return await context.Imagen
                .AsNoTracking()
                .Where(i => i.ImagenId == id)
                .Select(i => new ImagenResultado { Datos = i.DatosImagen, Formato = i.TipoImagen })
                .FirstOrDefaultAsync();
        }

        public async Task<ImagenResultado?> ObtenerFotoDelSitioPublicoAsync(int id)
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            return await context.ImagenesBomberos
                .AsNoTracking()
                .Where(i => i.ImagenId == id)
                .Where(i =>
                    context.Bomberos.Any(b => b.UsuarioId == i.UsuarioId
                        && (b.Estado == EstadoBombero.CuerpoActivo || b.Estado == EstadoBombero.Reserva))
                    || context.ComisionDirectivas.Any(c => c.UsuarioId == i.UsuarioId
                        && c.Estado == EstadoComisionDirectiva.Activo))
                .Select(i => new ImagenResultado { Datos = i.DatosImagen, Formato = i.TipoImagen })
                .FirstOrDefaultAsync();
        }

        public async Task GuardarFotoDeUsuarioAsync(int usuarioId, string nombreImagen, string tipoImagen, string base64)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(usuarioId);

            await using var context = await _fabrica.CreateDbContextAsync();
            var foto = await context.Imagen
                .OfType<ImagenPersonal>()
                .FirstOrDefaultAsync(i => i.UsuarioId == usuarioId);

            if (foto is null)
            {
                foto = new ImagenPersonal { UsuarioId = usuarioId };
                context.Imagen.Add(foto);
            }

            foto.NombreImagen = nombreImagen;
            foto.TipoImagen = tipoImagen;
            foto.Base64Imagen = base64;

            // Como antes: una imagen que no cumple sus anotaciones no se guarda.
            Validator.ValidateObject(foto, new ValidationContext(foto), validateAllProperties: true);
            await context.SaveChangesAsync();
        }
    }
}
