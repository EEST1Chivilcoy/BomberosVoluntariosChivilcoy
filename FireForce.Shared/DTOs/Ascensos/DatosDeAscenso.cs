using System.ComponentModel.DataAnnotations;
using FireForce.Shared.Enums;

namespace FireForce.Shared.DTOs.Ascensos
{
    /// <summary>Códigos de los problemas de ascensos a los que la pantalla reacciona.</summary>
    public static class CodigosDeAscensos
    {
        /// <summary>
        /// El grado del bombero cambió desde que se abrió el formulario (por ejemplo, otro ascenso
        /// registrado mientras tanto).
        /// </summary>
        public const string GradoCambiado = "ascensos.grado-cambiado";

        /// <summary>El bombero ya tiene el grado más alto: pudo ascender mientras el formulario estaba abierto.</summary>
        public const string GradoMaximo = "ascensos.grado-maximo";

        /// <summary>El bombero elegido ya no existe: pudo borrarse mientras el formulario estaba abierto.</summary>
        public const string BomberoInexistente = "ascensos.bombero-inexistente";

        public const string FechaFutura = "ascensos.fecha-futura";

        /// <summary>El bombero tiene un grado que no existe en el escalafón.</summary>
        public const string GradoInvalido = "ascensos.grado-invalido";

        /// <summary>Los problemas que se deben a una lista de bomberos cargada antes de un cambio.</summary>
        public static bool PorDatosViejos(string? codigo) =>
            codigo is GradoCambiado or GradoMaximo or BomberoInexistente;
    }

    /// <summary>
    /// Datos de un ascenso nuevo. Lo usan el formulario de la pantalla y el servicio, así las
    /// reglas de formato se escriben una sola vez.
    /// </summary>
    public class DatosDeAscenso
    {
        /// <summary>Ficha del bombero que asciende.</summary>
        [Required(ErrorMessage = "Elegí el bombero.")]
        public int? BomberoId { get; set; }

        /// <summary>
        /// Grado al que asciende. Tiene que ser el siguiente al grado actual del bombero: un ascenso
        /// sube un grado por vez. El servicio lo compara con el grado que tiene en la base, así un
        /// formulario abierto desde antes no asciende dos veces.
        /// </summary>
        [Required(ErrorMessage = "Elegí un bombero que pueda ascender.")]
        [EnumDataType(typeof(EscalafonJerarquico), ErrorMessage = "El grado no existe en el escalafón.")]
        public EscalafonJerarquico? GradoNuevo { get; set; }

        [Required(ErrorMessage = "Ingresá la fecha del ascenso.")]
        public DateOnly? Fecha { get; set; } = DateOnly.FromDateTime(DateTime.Today);

        [StringLength(255, ErrorMessage = "La descripción no puede superar los 255 caracteres.")]
        public string? Descripcion { get; set; }

        [Required(ErrorMessage = "Ingresá el número de libro.")]
        [Range(1, int.MaxValue, ErrorMessage = "El número de libro tiene que ser mayor que cero.")]
        public int? NumeroLibro { get; set; }

        [Required(ErrorMessage = "Ingresá el número de acta.")]
        [Range(1, int.MaxValue, ErrorMessage = "El número de acta tiene que ser mayor que cero.")]
        public int? NumeroActa { get; set; }
    }
}
