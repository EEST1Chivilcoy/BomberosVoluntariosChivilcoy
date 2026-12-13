using FireForce.Shared.Enums;
using FireForce.Shared.Enums.Discriminadores;

namespace FireForce.Shared.DTOs.Selectores
{
    /// <summary>
    /// Un vehículo de la flota que sale a servicio (un móvil o una embarcación), con lo necesario
    /// para elegirlo en un <c>Select</c>.
    /// </summary>
    /// <param name="Id">Identificador del vehículo.</param>
    /// <param name="Tipo">Móvil o embarcación.</param>
    public sealed record MovilParaSelector(
        int Id,
        string NumeroMovil,
        TipoVehiculo Tipo,
        TipoEstadoMovil Estado);
}
