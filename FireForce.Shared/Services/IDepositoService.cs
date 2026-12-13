using FireForce.Shared.DTOs.Deposito;
using FireForce.Shared.Resultados;

namespace FireForce.Shared.Services
{
    /// <summary>
    /// Materiales del depósito y sus movimientos. Un movimiento cambia el stock del material en la
    /// misma operación: una entrada lo suma; una salida o una baja lo resta y no lo deja por debajo
    /// de cero; un movimiento de entrada y salida no lo cambia.
    /// </summary>
    /// <remarks>
    /// Qué movimientos descuentan stock está sin definir (pregunta para el PO, plan sección 6.1):
    /// mientras tanto se conserva el comportamiento que ya tenía el servicio.
    /// </remarks>
    public interface IDepositoService
    {
        /// <summary>Todos los materiales, ordenados por nombre.</summary>
        Task<IReadOnlyList<MaterialParaLista>> ObtenerMaterialesAsync();

        /// <summary>Los datos de un material para editarlo, o <see cref="CodigosDeDeposito.MaterialNoEncontrado"/>.</summary>
        Task<Resultado<DatosDeMaterial>> ObtenerParaEditarAsync(int materialId);

        /// <summary>Da de alta un material, le genera el código y devuelve su id.</summary>
        Task<Resultado<int>> AgregarMaterialAsync(DatosDeMaterial datos);

        /// <summary>Guarda los cambios de un material. El código es obligatorio y no se repite.</summary>
        Task<Resultado> EditarMaterialAsync(int materialId, DatosDeMaterial datos);

        /// <summary>Los movimientos, del más reciente al más antiguo, filtrados si se indica.</summary>
        Task<IReadOnlyList<MovimientoParaLista>> ObtenerMovimientosAsync(FiltroDeMovimientos? filtro = null);

        /// <summary>Registra un movimiento y actualiza el stock del material; devuelve su id.</summary>
        Task<Resultado<int>> RegistrarMovimientoAsync(DatosDeMovimiento datos);
    }
}
