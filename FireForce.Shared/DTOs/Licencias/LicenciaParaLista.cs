using FireForce.Shared.Enums;
using FireForce.Shared.Extensions;

namespace FireForce.Shared.DTOs.Licencias
{
    /// <summary>Una licencia, como la muestran el listado, su detalle y las pendientes de aprobación.</summary>
    /// <param name="Id">Identificador de la licencia.</param>
    /// <param name="BomberoId">Ficha del bombero que pidió la licencia.</param>
    /// <param name="Dias">Duración en días, contando el primero y el último.</param>
    /// <param name="MotivoDeRechazo">Por qué se rechazó; <c>null</c> si no se rechazó o si no se cargó un motivo.</param>
    public sealed record LicenciaParaLista(
        int Id,
        int BomberoId,
        int NumeroLegajo,
        string ApellidoYNombre,
        TipoLicencia Tipo,
        TipoEstadoLicencia Estado,
        DateOnly Desde,
        DateOnly Hasta,
        int Dias,
        string? Descripcion,
        string? MotivoDeRechazo)
    {
        public string TipoParaMostrar => Tipo.GetDisplayName();

        public string EstadoParaMostrar => Estado.GetDisplayName();
    }
}
