using System.Text.Json.Serialization;

namespace FireForce.Shared.Resultados
{
    /// <summary>
    /// Lo que tienen en común <see cref="Resultado"/> y <see cref="Resultado{T}"/>: éxito, con sus
    /// advertencias, o un <see cref="Resultados.Problema"/> que cortó la operación.
    /// </summary>
    public interface IResultado
    {
        /// <summary>El error que cortó la operación, o <c>null</c> si salió bien.</summary>
        Problema? Problema { get; }

        /// <summary>Avisos de una operación exitosa. En un fallo, siempre vacía.</summary>
        IReadOnlyList<Advertencia> Advertencias { get; }

        bool Exitoso { get; }
    }

    /// <summary>
    /// Lo que devuelve una operación de un servicio que, si sale bien, no devuelve ningún valor.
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
    /// Desde un servicio: <c>return Resultado.Ok();</c>, <c>return Resultado.Ok(advertencias);</c>,
    /// <c>return Resultado.ConValor(dto);</c> (que da un <see cref="Resultado{T}"/>) o directamente
    /// <c>return Problema.NoEncontrado(...);</c>, que se convierte solo. Los dos tipos no se
    /// convierten entre sí: un método que promete un valor no puede devolver un resultado sin él,
    /// ni al revés.
    /// </para>
    /// </remarks>
    public sealed class Resultado : IResultado
    {
        [JsonConstructor]
        public Resultado(Problema? problema, IReadOnlyList<Advertencia>? advertencias)
        {
            Problema = problema;
            Advertencias = problema is null ? advertencias ?? Array.Empty<Advertencia>() : Array.Empty<Advertencia>();
        }

        [JsonPropertyName("problema")]
        public Problema? Problema { get; }

        [JsonPropertyName("advertencias")]
        public IReadOnlyList<Advertencia> Advertencias { get; }

        [JsonIgnore]
        public bool Exitoso => Problema is null;

        public static Resultado Ok(params Advertencia[] advertencias) => new(null, advertencias);

        public static Resultado Ok(IEnumerable<Advertencia> advertencias) => new(null, advertencias.ToArray());

        public static Resultado<T> ConValor<T>(T valor, params Advertencia[] advertencias) => new(valor, null, advertencias);

        public static Resultado<T> ConValor<T>(T valor, IEnumerable<Advertencia> advertencias) => new(valor, null, advertencias.ToArray());

        public static Resultado Fallo(Problema problema) => new(problema ?? throw new ArgumentNullException(nameof(problema)), null);

        public static implicit operator Resultado(Problema problema) => Fallo(problema);
    }

    /// <summary>
    /// Lo que devuelve una operación que, si sale bien, devuelve un valor (un id, un DTO). Se crea
    /// con <see cref="Resultado.ConValor{T}(T, Advertencia[])"/> o devolviendo un <see cref="Problema"/>.
    /// </summary>
    public sealed class Resultado<T> : IResultado
    {
        [JsonConstructor]
        public Resultado(T? valor, Problema? problema, IReadOnlyList<Advertencia>? advertencias)
        {
            Problema = problema;
            Advertencias = problema is null ? advertencias ?? Array.Empty<Advertencia>() : Array.Empty<Advertencia>();
            Valor = problema is null ? valor : default;
        }

        /// <summary>El valor de una operación exitosa. En un fallo, el valor por defecto.</summary>
        [JsonPropertyName("valor")]
        public T? Valor { get; }

        [JsonPropertyName("problema")]
        public Problema? Problema { get; }

        [JsonPropertyName("advertencias")]
        public IReadOnlyList<Advertencia> Advertencias { get; }

        [JsonIgnore]
        public bool Exitoso => Problema is null;

        public static Resultado<T> Fallo(Problema problema) => new(default, problema ?? throw new ArgumentNullException(nameof(problema)), null);

        public static implicit operator Resultado<T>(Problema problema) => Fallo(problema);
    }
}
