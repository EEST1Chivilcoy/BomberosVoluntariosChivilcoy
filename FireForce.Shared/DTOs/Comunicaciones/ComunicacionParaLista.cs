using FireForce.Shared.DTOs.Selectores;
using FireForce.Shared.Enums;
using FireForce.Shared.Extensions;

namespace FireForce.Shared.DTOs.Comunicaciones
{
    /// <summary>Un equipo de comunicación, con lo que muestra la lista.</summary>
    /// <param name="BomberoId">Ficha del bombero que lo tiene asignado, si lo hay.</param>
    /// <param name="MovilId">Móvil que lo tiene asignado, si lo hay.</param>
    public sealed record ComunicacionParaLista(
        int Id,
        string NroEquipo,
        string? Marca,
        string? Modelo,
        string? NroSerie,
        TipoEstadoHandie Estado,
        int? BomberoId,
        int? NumeroLegajo,
        string? BomberoApellidoYNombre,
        int? MovilId,
        string? NumeroMovil)
    {
        public string EstadoParaMostrar => Estado.GetDisplayName();

        public bool EstaAsignado => BomberoId is not null || MovilId is not null;
    }

    /// <summary>
    /// A quién se puede asignar un equipo: los bomberos y los móviles que no tienen otro equipo,
    /// más los que tiene asignados el equipo que se edita.
    /// </summary>
    public sealed record OpcionesDeAsignacion(
        IReadOnlyList<BomberoParaSelector> Bomberos,
        IReadOnlyList<MovilParaSelector> Moviles);
}
