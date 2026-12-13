using FireForce.Shared.DTOs.Salidas;
using FireForce.Shared.Resultados;

namespace FireForce.Shared.Services
{
    /// <summary>
    /// Las salidas (partes de intervención): la lista, el alta y la edición de cada tipo de
    /// emergencia. Recibe y devuelve DTO; un error de los datos o de una regla vuelve como
    /// <see cref="Problema"/>.
    /// </summary>
    public interface ISalidaService
    {
        /// <summary>Las salidas de un año, de la más reciente a la más vieja.</summary>
        Task<IReadOnlyList<SalidaParaLista>> ObtenerPorAnioAsync(int anio);

        /// <summary>El número de parte que sigue al último del año.</summary>
        Task<int> ObtenerProximoNumeroAsync(int anio);

        /// <summary>Los bomberos, los móviles activos y las fuerzas para los selectores del formulario.</summary>
        Task<OpcionesDeSalida> ObtenerOpcionesAsync();

        /// <summary>Los datos de una salida para editarla, con la clase de su tipo de emergencia.</summary>
        Task<Resultado<DatosDeSalida>> ObtenerParaEditarAsync(int anio, int numeroParte);

        /// <summary>Lo que muestra la planilla de intervención impresa.</summary>
        Task<Resultado<SalidaParaImprimir>> ObtenerParaImprimirAsync(int anio, int numeroParte);

        /// <summary>Da de alta una salida. Devuelve su año y número de parte.</summary>
        Task<Resultado<NumeroDeParte>> AgregarAsync(DatosDeSalida datos);

        /// <summary>Guarda los cambios de una salida. El número, el año y el tipo no cambian.</summary>
        Task<Resultado<NumeroDeParte>> EditarAsync(int salidaId, DatosDeSalida datos);
    }
}
