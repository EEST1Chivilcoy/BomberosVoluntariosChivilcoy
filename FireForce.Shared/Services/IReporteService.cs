using FireForce.Shared.DTOs.Reportes;

namespace FireForce.Shared.Services
{
    /// <summary>Consultas de los reportes: choferes, historial de bomberos e historial de móviles.</summary>
    public interface IReporteService
    {
        /// <summary>Los bomberos que son choferes, por número de legajo, filtrados por el vencimiento del registro si se indica.</summary>
        Task<IReadOnlyList<ChoferParaReporte>> ObtenerChoferesAsync(FiltroDeChoferes? filtro = null);

        /// <summary>Todos los bomberos con sus datos de contacto, por número de legajo.</summary>
        Task<IReadOnlyList<BomberoParaHistorial>> ObtenerHistorialDeBomberosAsync();

        /// <summary>Los móviles de cada salida registrada, con los kilómetros de llegada y si cargaron combustible.</summary>
        Task<IReadOnlyList<MovilEnSalidaParaHistorial>> ObtenerHistorialDeMovilesAsync();
    }
}
