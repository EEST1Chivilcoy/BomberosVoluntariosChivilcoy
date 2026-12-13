using System.Text.Json.Serialization;

namespace FireForce.Shared.Resultados
{
    /// <summary>
    /// Lo que devuelve una operación de un servicio: éxito, con sus advertencias, o un
    /// <see cref="Resultados.Problema"/> que la cortó.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Un error no se lanza como excepción: se devuelve. Una excepción queda para lo que no se
    /// espera (la base no responde, un error de programación).
    /// </para>
    /// <para>
    /// Un error corta la operación: no se guardó nada y no hay advertencias. Una advertencia no
    /// corta: la operación se hizo y la advertencia viaja en <see cref="Advertencias"/>.
    /// </para>
    /// <para>
    /// Desde un servicio: <c>return Resultado.Ok();</c>, <c>return Resultado.Ok(dto);</c> o
    /// directamente <c>return Problema.NoEncontrado(...);</c>, que se convierte solo.
    /// </para>
    /// </remarks>
    public class Resultado
    {
        [JsonConstructor]
        public Resultado(Problema? problema, IReadOnlyList<Advertencia>? advertencias)
        {
            Problema = problema;
            Advertencias = problema is null ? advertencias ?? Array.Empty<Advertencia>() : Array.Empty<Advertencia>();
        }

        /// <summary>El error que cortó la operación, o <c>null</c> si salió bien.</summary>
        [JsonPropertyName("problema")]
        public Problema? Problema { get; }

        /// <summary>Avisos de una operación exitosa. En un fallo, siempre vacía.</summary>
        [JsonPropertyName("advertencias")]
        public IReadOnlyList<Advertencia> Advertencias { get; }

        [JsonIgnore]
        public bool Exitoso => Problema is null;

        public static Resultado Ok(params Advertencia[] advertencias) => new(null, advertencias);

        public static Resultado<T> Ok<T>(T valor, params Advertencia[] advertencias) => new(valor, null, advertencias);

        public static Resultado Fallo(Problema problema) => new(problema ?? throw new ArgumentNullException(nameof(problema)), null);

        public static Resultado<T> Fallo<T>(Problema problema) => new(default, problema ?? throw new ArgumentNullException(nameof(problema)), null);

        public static implicit operator Resultado(Problema problema) => Fallo(problema);
    }

    /// <summary>Resultado de una operación que, si sale bien, devuelve un valor (un id, un DTO).</summary>
    public sealed class Resultado<T> : Resultado
    {
        [JsonConstructor]
        public Resultado(T? valor, Problema? problema, IReadOnlyList<Advertencia>? advertencias)
            : base(problema, advertencias)
        {
            Valor = problema is null ? valor : default;
        }

        /// <summary>El valor de una operación exitosa. En un fallo, el valor por defecto.</summary>
        [JsonPropertyName("valor")]
        public T? Valor { get; }

        public static implicit operator Resultado<T>(Problema problema) => Fallo<T>(problema);
    }
}
