using FireForce.Shared.Enums;
using FireForce.Shared.Extensions;

namespace FireForce.Shared.DTOs.Ascensos
{
    /// <summary>Un ascenso, como lo muestra el listado.</summary>
    /// <param name="Id">Identificador del ascenso.</param>
    /// <param name="BomberoId">Ficha del bombero que ascendió.</param>
    public sealed record AscensoParaLista(
        int Id,
        int BomberoId,
        int NumeroLegajo,
        string ApellidoYNombre,
        DateOnly Fecha,
        string? Descripcion,
        EscalafonJerarquico GradoAnterior,
        EscalafonJerarquico GradoNuevo,
        int NumeroLibro,
        int NumeroActa)
    {
        public string GradoAnteriorParaMostrar => GradoAnterior.GetDisplayName();

        public string GradoNuevoParaMostrar => GradoNuevo.GetDisplayName();
    }

    /// <summary>Un bombero, con lo necesario para elegirlo en el formulario de ascenso.</summary>
    /// <param name="Id">Identificador de la ficha de bombero.</param>
    /// <param name="GradoSiguiente">
    /// Grado al que puede ascender, o <c>null</c> si ya tiene el grado más alto.
    /// </param>
    public sealed record BomberoParaAscenso(
        int Id,
        int NumeroLegajo,
        string ApellidoYNombre,
        EscalafonJerarquico GradoActual,
        EscalafonJerarquico? GradoSiguiente)
    {
        public string GradoActualParaMostrar => GradoActual.GetDisplayName();
    }
}
