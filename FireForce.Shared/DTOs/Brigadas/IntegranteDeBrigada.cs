namespace FireForce.Shared.DTOs.Brigadas
{
    /// <summary>Un bombero que integra una brigada, o que se puede agregar a ella.</summary>
    /// <param name="BomberoId">Ficha del bombero.</param>
    public sealed record IntegranteDeBrigada(int BomberoId, int NumeroLegajo, string ApellidoYNombre);
}
