using FireForce.Shared.Enums;
using FireForce.Shared.Extensions;

namespace FireForce.Shared.DTOs.Sanciones
{
    /// <summary>Una sanción, como la muestra el listado.</summary>
    /// <param name="Id">Identificador de la sanción.</param>
    /// <param name="BomberoId">Ficha del bombero sancionado.</param>
    /// <param name="Dias">
    /// Duración en días, contando el primero y el último. Solo la tiene el tipo
    /// <see cref="TipoSancion.Sancion"/>; en los demás es <c>null</c>.
    /// </param>
    public sealed record SancionParaLista(
        int Id,
        int BomberoId,
        int NumeroLegajo,
        string ApellidoYNombre,
        TipoSancion Tipo,
        AreaSancion Area,
        DateOnly FechaDesde,
        DateOnly? FechaHasta,
        int? Dias,
        string? Descripcion)
    {
        public string TipoParaMostrar => Tipo.GetDisplayName();

        public string AreaParaMostrar => Area.GetDisplayName();
    }
}
