using FireForce.Shared.DTOs.Sanciones;
using FireForce.Shared.Resultados;

namespace FireForce.Shared.Services
{
    /// <summary>Sanciones de los bomberos.</summary>
    public interface ISancionService
    {
        /// <summary>Todas las sanciones, de la más reciente a la más antigua.</summary>
        Task<IReadOnlyList<SancionParaLista>> ObtenerTodasAsync();

        /// <summary>
        /// Registra una sanción. Una sanción de tipo <see cref="Enums.TipoSancion.Baja"/> pasa además
        /// al bombero a estado <see cref="Enums.EstadoBombero.Baja"/>, en la misma operación, y lo
        /// avisa con una advertencia. No toca el acceso al sistema: deshabilitar al usuario lo decide
        /// un administrador en Usuarios.
        /// </summary>
        /// <returns>El identificador de la sanción creada.</returns>
        Task<Resultado<int>> RegistrarAsync(DatosDeSancion datos);
    }
}
