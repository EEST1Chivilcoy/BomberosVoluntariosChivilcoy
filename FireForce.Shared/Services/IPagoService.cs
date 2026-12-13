using FireForce.Shared.DTOs.Socios;
using FireForce.Shared.Resultados;

namespace FireForce.Shared.Services
{
    /// <summary>
    /// Pagos de los socios: los registra secretaría o administración desde Pagos, o un cobrador
    /// desde Cobranza, y quedan pendientes hasta que se confirman o se rechazan.
    /// </summary>
    public interface IPagoService
    {
        /// <summary>
        /// Los pagos con fecha entre <paramref name="desde"/> y <paramref name="hasta"/> (días
        /// completos; sin fecha, sin límite), del más nuevo al más viejo. Con
        /// <paramref name="texto"/>, solo los de los socios que lo tienen en el nombre y apellido o
        /// en el número.
        /// </summary>
        Task<IReadOnlyList<PagoParaLista>> BuscarAsync(DateTime? desde, DateTime? hasta, string? texto);

        /// <summary>Los pagos pendientes de confirmación, del más viejo al más nuevo.</summary>
        Task<IReadOnlyList<PagoParaLista>> ObtenerPendientesAsync();

        /// <summary>Cuántos pagos están pendientes de confirmación, sin importar su fecha.</summary>
        Task<int> ContarPendientesAsync();

        /// <summary>Los cobradores, para elegir quién recibió un pago.</summary>
        Task<IReadOnlyList<CobradorParaSelector>> ObtenerCobradoresAsync();

        /// <summary>Registra un pago en efectivo, pendiente de confirmación, y devuelve su id.</summary>
        Task<Resultado<int>> RegistrarAsync(DatosDePago datos);

        /// <summary>
        /// Registra un pago en efectivo desde Cobranza, a nombre de la ficha de cobrador de quien
        /// tiene la sesión iniciada, y devuelve su id. Falla con
        /// <c>pagos.sin-ficha-de-cobrador</c> si no tiene una.
        /// </summary>
        Task<Resultado<int>> RegistrarEnCobranzaAsync(DatosDePagoDeCobranza datos);

        /// <summary>Confirma un pago pendiente. Falla si ya no está pendiente.</summary>
        Task<Resultado> ConfirmarAsync(int pagoId);

        /// <summary>Rechaza un pago pendiente con un motivo. Falla si ya no está pendiente.</summary>
        Task<Resultado> RechazarAsync(int pagoId, DatosDeRechazo datos);
    }
}
