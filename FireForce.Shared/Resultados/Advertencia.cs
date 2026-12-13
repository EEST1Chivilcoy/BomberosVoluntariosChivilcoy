using System.Text.Json.Serialization;

namespace FireForce.Shared.Resultados
{
    /// <summary>
    /// Aviso de una operación que se hizo igual: no la corta. Va dentro de un resultado exitoso.
    /// </summary>
    /// <param name="Codigo">Código estable, con la misma forma que <see cref="Problema.Codigo"/>: <c>modulo.motivo</c>.</param>
    /// <param name="Mensaje">Texto para la persona que usa el sistema.</param>
    public sealed record Advertencia(
        [property: JsonPropertyName("codigo")] string Codigo,
        [property: JsonPropertyName("mensaje")] string Mensaje);
}
