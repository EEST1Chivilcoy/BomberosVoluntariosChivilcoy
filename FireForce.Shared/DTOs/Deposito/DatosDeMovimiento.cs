using System.ComponentModel.DataAnnotations;
using FireForce.Shared.Enums;
using FireForce.Shared.Extensions;

namespace FireForce.Shared.DTOs.Deposito
{
    /// <summary>
    /// Lo que se carga de un movimiento de materiales. El destino es opcional: un bombero, un
    /// móvil, la comisión directiva o ninguno.
    /// </summary>
    public sealed class DatosDeMovimiento
    {
        [Required(ErrorMessage = "Elegí el tipo de movimiento.")]
        [EnumDataType(typeof(TipoMovimiento), ErrorMessage = "El tipo de movimiento no existe.")]
        public TipoMovimiento? Tipo { get; set; }

        [Required(ErrorMessage = "Ingresá la cantidad.")]
        [Range(1, int.MaxValue, ErrorMessage = "La cantidad tiene que ser mayor que cero.")]
        public int? Cantidad { get; set; }

        [Required(ErrorMessage = "Elegí el material.")]
        public int? MaterialId { get; set; }

        /// <summary>Ficha del bombero que recibe el material, si lo recibe un bombero.</summary>
        public int? BomberoId { get; set; }

        /// <summary>Móvil que recibe el material, si lo recibe un móvil.</summary>
        public int? MovilId { get; set; }

        public bool ParaComisionDirectiva { get; set; }

        public string? Observaciones { get; set; }
    }

    /// <summary>Filtro de la lista de movimientos: por bombero, por móvil o por material.</summary>
    public sealed record FiltroDeMovimientos(int? BomberoId = null, int? MovilId = null, int? MaterialId = null);

    /// <summary>Un movimiento, con lo que muestra la lista.</summary>
    /// <param name="Destino">El bombero, el móvil, "Comisión Directiva" o "No asignado".</param>
    public sealed record MovimientoParaLista(
        int Id,
        DateTime Fecha,
        TipoMovimiento Tipo,
        string Material,
        int Cantidad,
        string Destino)
    {
        public string TipoParaMostrar => Tipo.GetDisplayName();
    }
}
