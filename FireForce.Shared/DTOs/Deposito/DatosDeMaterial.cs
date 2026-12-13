using System.ComponentModel.DataAnnotations;
using FireForce.Shared.Enums;
using FireForce.Shared.Extensions;

namespace FireForce.Shared.DTOs.Deposito
{
    /// <summary>Códigos de los problemas de Depósito.</summary>
    public static class CodigosDeDeposito
    {
        public const string MaterialNoEncontrado = "deposito.material-no-encontrado";
        public const string CodigoObligatorio = "deposito.codigo-obligatorio";
        public const string CodigoRepetido = "deposito.codigo-repetido";
        public const string BomberoInexistente = "deposito.bombero-inexistente";
        public const string MovilInexistente = "deposito.movil-inexistente";

        /// <summary>El movimiento dejaría el stock del material por debajo de cero.</summary>
        public const string StockInsuficiente = "deposito.stock-insuficiente";
    }

    /// <summary>
    /// Lo que se carga de un material, al darlo de alta o al editarlo. En el alta el código no se
    /// carga: lo genera el sistema a partir del número del material.
    /// </summary>
    public sealed class DatosDeMaterial
    {
        [Required(ErrorMessage = "El nombre del material es obligatorio.")]
        [StringLength(255, ErrorMessage = "El nombre no puede superar los 255 caracteres.")]
        public string? Descripcion { get; set; }

        /// <summary>Solo en la edición: en el alta lo genera el sistema.</summary>
        [StringLength(255, ErrorMessage = "El código no puede superar los 255 caracteres.")]
        public string? Codigo { get; set; }

        [Required(ErrorMessage = "Ingresá el stock.")]
        [Range(0, int.MaxValue, ErrorMessage = "El stock no puede ser negativo.")]
        public int? Stock { get; set; } = 0;

        [Required(ErrorMessage = "Elegí el rubro.")]
        [EnumDataType(typeof(TipoRubro), ErrorMessage = "El rubro elegido no existe.")]
        public TipoRubro? Rubro { get; set; }

        [Required(ErrorMessage = "Ingresá la fecha de alta.")]
        public DateTime? FechaAlta { get; set; } = DateTime.Today;
    }

    /// <summary>Un material, con lo que muestra la lista.</summary>
    public sealed record MaterialParaLista(int Id, DateTime FechaAlta, string Descripcion, TipoRubro Rubro, int Stock, string? Codigo)
    {
        public string RubroParaMostrar => Rubro.GetDisplayName();
    }
}
