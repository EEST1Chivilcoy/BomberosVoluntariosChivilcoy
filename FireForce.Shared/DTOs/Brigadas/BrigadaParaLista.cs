namespace FireForce.Shared.DTOs.Brigadas
{
    /// <summary>Una brigada, con lo que muestra la lista.</summary>
    /// <param name="Encargado">Apellido y nombre del encargado.</param>
    public sealed record BrigadaParaLista(int Id, string Nombre, string Encargado);
}
