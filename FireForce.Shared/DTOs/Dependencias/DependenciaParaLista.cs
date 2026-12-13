namespace FireForce.Shared.DTOs.Dependencias
{
    /// <summary>Una dependencia, con lo que muestra la lista.</summary>
    /// <param name="EncargadoId">Ficha del bombero encargado.</param>
    public sealed record DependenciaParaLista(
        int Id,
        string Nombre,
        int EncargadoId,
        string EncargadoApellidoYNombre,
        int CantidadDeIntegrantes);

    /// <summary>
    /// Una dependencia con sus integrantes, para la ventana que los administra. El encargado no
    /// figura entre los integrantes.
    /// </summary>
    public sealed record DependenciaDetalle(
        int Id,
        string Nombre,
        int EncargadoId,
        string EncargadoApellidoYNombre,
        IReadOnlyList<IntegranteDeDependencia> Integrantes);

    /// <summary>Un bombero que integra una dependencia.</summary>
    /// <param name="BomberoId">Ficha del bombero.</param>
    public sealed record IntegranteDeDependencia(int BomberoId, int NumeroLegajo, string ApellidoYNombre);
}
