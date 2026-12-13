using System.ComponentModel.DataAnnotations;
using FireForce.Shared.Resultados;

namespace FireForce.Shared.Validacion
{
    /// <summary>
    /// Valida un DTO con sus Data Annotations, las mismas que lee el formulario de Ant Design.
    /// </summary>
    public static class ValidationHelper
    {
        /// <summary>
        /// Devuelve el problema de validación del DTO, con los mensajes por campo, o <c>null</c> si
        /// es válido. Es lo que usa un servicio del patrón antes de aplicar sus reglas de negocio.
        /// </summary>
        public static Problema? ProblemaDeValidacion(object dto)
        {
            var errores = Errores(dto);
            if (errores.Count == 0)
                return null;

            var porCampo = new Dictionary<string, List<string>>();
            foreach (var error in errores)
            {
                var mensaje = error.ErrorMessage ?? "El valor no es válido.";
                var campos = error.MemberNames.Any() ? error.MemberNames : new[] { string.Empty };
                foreach (var campo in campos)
                {
                    if (!porCampo.TryGetValue(campo, out var mensajes))
                        porCampo[campo] = mensajes = new List<string>();
                    mensajes.Add(mensaje);
                }
            }

            return Problema.Validacion(porCampo.ToDictionary(p => p.Key, p => p.Value.ToArray()));
        }

        /// <summary>
        /// Lanza una <see cref="ValidationException"/> si el objeto no es válido. Es la forma
        /// anterior, que usan los servicios que todavía no pasaron al patrón; un servicio nuevo usa
        /// <see cref="ProblemaDeValidacion"/>.
        /// </summary>
        public static void Validar(object viewModel)
        {
            var errores = Errores(viewModel);
            if (errores.Count > 0)
            {
                string detalle = string.Join(Environment.NewLine, errores.Select(r => r.ErrorMessage));
                throw new ValidationException($"Existen errores de validación: {Environment.NewLine}{detalle}");
            }
        }

        private static List<ValidationResult> Errores(object objeto)
        {
            var contexto = new ValidationContext(objeto, serviceProvider: null, items: null);
            var resultados = new List<ValidationResult>();
            Validator.TryValidateObject(objeto, contexto, resultados, validateAllProperties: true);
            return resultados;
        }
    }
}
