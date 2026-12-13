using AntDesign;
using FireForce.Shared.Resultados;
using Microsoft.Extensions.Logging;

namespace FireForce.Client.Helpers
{
    /// <summary>
    /// Muestra un <see cref="Resultado"/> o un <see cref="Resultado{T}"/> con los mensajes emergentes de Ant Design.
    /// </summary>
    /// <remarks>
    /// Los errores por campo los marca <c>ErroresDelServicio</c> dentro del formulario; acá van el
    /// detalle del problema y los errores que no son de un campo.
    /// </remarks>
    public static class MensajesDeResultado
    {
        /// <summary>
        /// Si la operación falló, muestra el error. Si salió bien, muestra <paramref name="exito"/>
        /// (cuando se indica) y una advertencia por cada una del resultado.
        /// </summary>
        public static void Mostrar(this IMessageService mensajes, IResultado resultado, string? exito = null)
        {
            if (resultado.Problema is { } problema)
            {
                mensajes.Error(TextoDelProblema(problema));
                return;
            }

            if (!string.IsNullOrEmpty(exito))
                mensajes.Success(exito);

            foreach (var advertencia in resultado.Advertencias)
                mensajes.Warning(advertencia.Mensaje);
        }

        /// <summary>
        /// Avisa un error inesperado, que no es un <see cref="Problema"/> (por ejemplo, la base no
        /// responde): a la persona, un texto fijo; al registro, la excepción completa.
        /// </summary>
        /// <param name="queFallo">Qué no se pudo hacer, sin punto final: "No se pudo guardar la parte del vehículo".</param>
        public static void ErrorInesperado(this IMessageService mensajes, ILogger logger, Exception excepcion, string queFallo)
        {
            logger.LogError(excepcion, "{QueFallo}", queFallo);
            mensajes.Error($"{queFallo}. Probá de nuevo y, si se repite, avisale al administrador.");
        }

        /// <summary>El texto para mostrarle a la persona: el detalle, o el título si no hay, más los errores generales.</summary>
        public static string TextoDelProblema(Problema problema)
        {
            var texto = string.IsNullOrWhiteSpace(problema.Detalle) ? problema.Titulo : problema.Detalle;
            if (problema.Errores is not null && problema.Errores.TryGetValue(string.Empty, out var generales) && generales.Length > 0)
                texto = string.Join(" ", new[] { texto }.Concat(generales));
            return texto;
        }
    }
}
