namespace FireForce.Shared.DTOs.Brigadas
{
    /// <summary>
    /// Lo que necesita la pantalla de integrantes de una brigada: quiénes la integran y a quiénes
    /// se puede agregar (todos los bomberos menos el encargado y los que ya la integran).
    /// </summary>
    public sealed record BrigadaParaIntegrantes(
        int Id,
        string Nombre,
        IReadOnlyList<IntegranteDeBrigada> Integrantes,
        IReadOnlyList<IntegranteDeBrigada> Candidatos);
}
