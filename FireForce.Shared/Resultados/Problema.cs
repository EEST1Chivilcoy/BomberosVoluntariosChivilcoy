using System.Text.Json.Serialization;

namespace FireForce.Shared.Resultados
{
    /// <summary>
    /// Error de una operación, con la forma de Problem Details (RFC 9457).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Los cinco miembros del estándar (<c>type</c>, <c>title</c>, <c>status</c>, <c>detail</c> e
    /// <c>instance</c>) llevan su nombre en inglés al serializarse, así un cliente HTTP lo lee como
    /// Problem Details sin conocer este tipo. Las extensiones propias son <c>codigo</c> y
    /// <c>errores</c>.
    /// </para>
    /// <para>
    /// <see cref="Tipo"/> identifica la categoría y no cambia nunca para una misma categoría.
    /// <see cref="Codigo"/> identifica el problema concreto, para que la pantalla o un cliente
    /// puedan reaccionar a uno en particular: se escribe <c>modulo.motivo</c>, en minúsculas y con
    /// guiones (por ejemplo, <c>partes-vehiculo.nombre-repetido</c>).
    /// </para>
    /// <para>
    /// Se crea con los métodos estáticos, uno por categoría, que fijan el tipo, el título y el
    /// estado HTTP.
    /// </para>
    /// </remarks>
    public sealed class Problema
    {
        /// <summary>URI que identifica la categoría del problema (<c>type</c>).</summary>
        [JsonPropertyName("type")]
        public string Tipo { get; init; } = "about:blank";

        /// <summary>Resumen de la categoría, igual para todos los problemas del mismo tipo (<c>title</c>).</summary>
        [JsonPropertyName("title")]
        public string Titulo { get; init; } = string.Empty;

        /// <summary>Código de estado HTTP que corresponde al problema (<c>status</c>).</summary>
        [JsonPropertyName("status")]
        public int Estado { get; init; }

        /// <summary>Explicación para la persona que usa el sistema, sobre este caso en particular (<c>detail</c>).</summary>
        [JsonPropertyName("detail")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Detalle { get; init; }

        /// <summary>URI de este caso en particular, si la hay (<c>instance</c>).</summary>
        [JsonPropertyName("instance")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Instancia { get; init; }

        /// <summary>Extensión propia: código estable del problema concreto, con la forma <c>modulo.motivo</c>.</summary>
        [JsonPropertyName("codigo")]
        public string Codigo { get; init; } = string.Empty;

        /// <summary>
        /// Extensión propia: mensajes por campo del DTO. La clave es el nombre de la propiedad, como
        /// la escribe el DTO (por ejemplo, <c>Nombre</c>); la clave vacía junta los errores que no
        /// son de un campo. Sin errores por campo, es <c>null</c>.
        /// </summary>
        [JsonPropertyName("errores")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public IReadOnlyDictionary<string, string[]>? Errores { get; init; }

        /// <summary>Prefijo de <see cref="Tipo"/> para las categorías propias.</summary>
        public const string PrefijoDeTipo = "urn:fireforce:problema:";

        /// <summary>
        /// Los datos recibidos no cumplen las Data Annotations del DTO (400). Es lo mismo que
        /// valida el formulario; si llega acá, la pantalla no lo frenó.
        /// </summary>
        public static Problema Validacion(IReadOnlyDictionary<string, string[]> errores, string codigo = "validacion") => new()
        {
            Tipo = PrefijoDeTipo + "validacion",
            Titulo = "Los datos no son válidos.",
            Estado = 400,
            // Sin errores de un campo no hay nada marcado: el texto sale del título y los errores generales.
            Detalle = errores.Keys.Any(campo => campo.Length > 0) ? "Revisá los campos marcados." : null,
            Codigo = codigo,
            Errores = errores,
        };

        /// <summary>
        /// La operación no cumple una regla de negocio que depende de la base o del resto del
        /// dominio (422). Con <paramref name="campo"/>, la pantalla marca además ese campo.
        /// </summary>
        public static Problema ReglaDeNegocio(string codigo, string detalle, string? campo = null) => new()
        {
            Tipo = PrefijoDeTipo + "regla-de-negocio",
            Titulo = "La operación no cumple una regla del sistema.",
            Estado = 422,
            Detalle = detalle,
            Codigo = codigo,
            Errores = ErroresDeUnCampo(campo, detalle),
        };

        /// <summary>
        /// La operación choca con datos que ya existen o que cambiaron mientras tanto (409), por
        /// ejemplo un valor que no se puede repetir.
        /// </summary>
        public static Problema Conflicto(string codigo, string detalle, string? campo = null) => new()
        {
            Tipo = PrefijoDeTipo + "conflicto",
            Titulo = "La operación choca con datos existentes.",
            Estado = 409,
            Detalle = detalle,
            Codigo = codigo,
            Errores = ErroresDeUnCampo(campo, detalle),
        };

        /// <summary>Lo que se pidió no existe (404).</summary>
        public static Problema NoEncontrado(string codigo, string detalle) => new()
        {
            Tipo = PrefijoDeTipo + "no-encontrado",
            Titulo = "No se encontró lo pedido.",
            Estado = 404,
            Detalle = detalle,
            Codigo = codigo,
        };

        /// <summary>Quien hace la operación no tiene permiso para hacerla (403).</summary>
        public static Problema SinPermiso(string codigo, string detalle) => new()
        {
            Tipo = PrefijoDeTipo + "sin-permiso",
            Titulo = "No tenés permiso para esta operación.",
            Estado = 403,
            Detalle = detalle,
            Codigo = codigo,
        };

        private static IReadOnlyDictionary<string, string[]>? ErroresDeUnCampo(string? campo, string mensaje) =>
            string.IsNullOrEmpty(campo) ? null : new Dictionary<string, string[]> { [campo] = new[] { mensaje } };
    }
}
