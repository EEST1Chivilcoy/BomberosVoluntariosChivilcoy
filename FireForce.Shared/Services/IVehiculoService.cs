using FireForce.Shared.DTOs.Vehiculos;
using FireForce.Shared.Enums;
using FireForce.Shared.Resultados;

namespace FireForce.Shared.Services
{
    /// <summary>
    /// Alta, edición, estado y consulta de las unidades de la flota: los móviles y las
    /// embarcaciones. El número de la unidad no se repite.
    /// </summary>
    /// <remarks>
    /// Lleva otro nombre que el servicio anterior, <c>FireForce.Client.Services.IVehiculoSalidaService</c>,
    /// que conserva para Salidas y Equipos autónomos sus tres métodos de lectura hasta la tanda de cierre.
    /// </remarks>
    public interface IVehiculoService
    {
        /// <summary>
        /// Las unidades en un estado, primero las que tienen un número solo de dígitos y en orden
        /// numérico, después las demás.
        /// </summary>
        Task<IReadOnlyList<VehiculoParaLista>> ObtenerPorEstadoAsync(TipoEstadoMovil estado);

        /// <summary>La unidad completa, o el problema <c>vehiculos.no-encontrado</c>.</summary>
        Task<Resultado<VehiculoDetalle>> ObtenerDetalleAsync(int id);

        /// <summary>Los datos de la unidad para el formulario de edición, o <c>vehiculos.no-encontrado</c>.</summary>
        Task<Resultado<VehiculoParaEditar>> ObtenerParaEditarAsync(int id);

        /// <summary>Da de alta una unidad con su foto, que es obligatoria (<c>vehiculos.sin-foto</c>), y devuelve su id.</summary>
        Task<Resultado<int>> AgregarAsync(DatosDeVehiculo datos, FotoDeVehiculo? foto);

        /// <summary>
        /// Guarda los cambios de una unidad. Sin foto nueva conserva la que tiene. Si cambia de
        /// móvil a embarcación o al revés, la unidad conserva su id y su historia; un móvil que
        /// figura en salidas, movimientos de materiales o tiene un equipo de comunicación no pasa a
        /// ser embarcación (<c>vehiculos.tipo-en-uso</c>).
        /// </summary>
        Task<Resultado> EditarAsync(int id, DatosDeVehiculo datos, FotoDeVehiculo? foto);

        /// <summary>Cambia el estado de la unidad (darla de baja o volver a activarla).</summary>
        Task<Resultado> CambiarEstadoAsync(int id, TipoEstadoMovil estado);
    }
}
