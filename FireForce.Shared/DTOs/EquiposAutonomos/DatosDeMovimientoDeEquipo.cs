using System.ComponentModel.DataAnnotations;
using FireForce.Shared.Enums;
using FireForce.Shared.Extensions;

namespace FireForce.Shared.DTOs.EquiposAutonomos
{
    /// <summary>A dónde va un equipo en un movimiento que lleva destino.</summary>
    public enum TipoDeDestinoDeEquipo
    {
        [Display(Name = "Dependencia")]
        Dependencia = 1,

        [Display(Name = "Unidad")]
        Unidad = 2,

        [Display(Name = "Otro")]
        Otro = 3
    }

    /// <summary>
    /// Los movimientos de un equipo autónomo. Un movimiento se nombra por el estado al que lleva
    /// al equipo (asignar lo deja activo). Lo usan el formulario, para ofrecer los movimientos, y
    /// el servicio, para controlarlos.
    /// </summary>
    public static class MovimientosDeEquipoAutonomo
    {
        private static readonly TipoEstadoEquipoAutonomo[] Todos =
        {
            TipoEstadoEquipoAutonomo.Baja,
            TipoEstadoEquipoAutonomo.Activo,
            TipoEstadoEquipoAutonomo.Stock,
            TipoEstadoEquipoAutonomo.Reparacion,
            TipoEstadoEquipoAutonomo.PruebaHidraulica
        };

        /// <summary>El nombre del movimiento que lleva al equipo a <paramref name="estadoNuevo"/>.</summary>
        public static string Nombre(TipoEstadoEquipoAutonomo estadoNuevo) => estadoNuevo switch
        {
            TipoEstadoEquipoAutonomo.Baja => "Dar de Baja",
            TipoEstadoEquipoAutonomo.Activo => "Asignar",
            TipoEstadoEquipoAutonomo.Stock => "Devolver al Stock",
            TipoEstadoEquipoAutonomo.Reparacion => "Reparación",
            TipoEstadoEquipoAutonomo.PruebaHidraulica => "Prueba Hidráulica",
            _ => estadoNuevo.GetDisplayName()
        };

        /// <summary>
        /// Los movimientos que se permiten desde el estado actual: un equipo en prueba hidráulica
        /// solo se da de baja o vuelve al stock.
        /// </summary>
        public static IReadOnlyList<TipoEstadoEquipoAutonomo> Permitidos(TipoEstadoEquipoAutonomo estadoActual) =>
            estadoActual == TipoEstadoEquipoAutonomo.PruebaHidraulica
                ? new[] { TipoEstadoEquipoAutonomo.Baja, TipoEstadoEquipoAutonomo.Stock }
                : Todos;

        /// <summary>Asignar, mandar a reparación y mandar a prueba hidráulica llevan un destino.</summary>
        public static bool LlevaDestino(TipoEstadoEquipoAutonomo? estadoNuevo) =>
            estadoNuevo is TipoEstadoEquipoAutonomo.Activo
                or TipoEstadoEquipoAutonomo.Reparacion
                or TipoEstadoEquipoAutonomo.PruebaHidraulica;

        /// <summary>
        /// Devolver al stock un equipo que estaba en prueba hidráulica registra la prueba: pide la
        /// fecha de vencimiento nueva.
        /// </summary>
        public static bool PideVencimiento(TipoEstadoEquipoAutonomo estadoActual, TipoEstadoEquipoAutonomo? estadoNuevo) =>
            estadoActual == TipoEstadoEquipoAutonomo.PruebaHidraulica && estadoNuevo == TipoEstadoEquipoAutonomo.Stock;
    }

    /// <summary>
    /// Lo que se carga de un movimiento de un equipo autónomo. El encargado no se carga: es el
    /// bombero de la cuenta que lo registra.
    /// </summary>
    public sealed class DatosDeMovimientoDeEquipo : IValidatableObject
    {
        /// <summary>El estado al que lleva el movimiento (asignar deja al equipo activo).</summary>
        [Required(ErrorMessage = "Elegí el tipo de movimiento.")]
        [EnumDataType(typeof(TipoEstadoEquipoAutonomo), ErrorMessage = "El tipo de movimiento no existe.")]
        public TipoEstadoEquipoAutonomo? EstadoNuevo { get; set; }

        [EnumDataType(typeof(TipoDeDestinoDeEquipo), ErrorMessage = "El tipo de destino no existe.")]
        public TipoDeDestinoDeEquipo? TipoDestino { get; set; }

        public int? DependenciaId { get; set; }

        /// <summary>La unidad de destino: un móvil o una embarcación.</summary>
        public int? VehiculoId { get; set; }

        public string? OtroDestino { get; set; }

        /// <summary>Solo al devolver al stock un equipo en prueba hidráulica.</summary>
        public DateTime? FechaVencimientoPruebaHidraulica { get; set; }

        /// <summary>
        /// El estado del equipo al abrir el formulario. Si otro movimiento lo cambió mientras tanto,
        /// el servicio no registra este, que se eligió viendo el estado anterior.
        /// </summary>
        public TipoEstadoEquipoAutonomo? EstadoAlAbrir { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (!MovimientosDeEquipoAutonomo.LlevaDestino(EstadoNuevo))
                yield break;

            switch (TipoDestino)
            {
                case null:
                    yield return new ValidationResult("Elegí el tipo de destino.", new[] { nameof(TipoDestino) });
                    break;
                case TipoDeDestinoDeEquipo.Dependencia when DependenciaId is null:
                    yield return new ValidationResult("Elegí la dependencia de destino.", new[] { nameof(DependenciaId) });
                    break;
                case TipoDeDestinoDeEquipo.Unidad when VehiculoId is null:
                    yield return new ValidationResult("Elegí la unidad de destino.", new[] { nameof(VehiculoId) });
                    break;
                case TipoDeDestinoDeEquipo.Otro when string.IsNullOrWhiteSpace(OtroDestino):
                    yield return new ValidationResult("Ingresá el destino.", new[] { nameof(OtroDestino) });
                    break;
            }
        }
    }

    /// <summary>El equipo tal como lo necesita el formulario de movimientos.</summary>
    public sealed record EquipoParaMovimiento(int Id, string NroSerie, TipoEstadoEquipoAutonomo Estado);

    /// <summary>Una fila de los movimientos de un equipo, del más nuevo al más viejo.</summary>
    /// <param name="Origen">El destino del movimiento anterior, o "N/A".</param>
    /// <param name="Destino">La dependencia, la unidad u otro destino, o "N/A".</param>
    public sealed record MovimientoDeEquipoParaLista(
        int Id,
        DateTime Fecha,
        string Origen,
        TipoEstadoEquipoAutonomo EstadoNuevo,
        string Destino)
    {
        public string EstadoParaMostrar => EstadoNuevo.GetDisplayName();
    }
}
