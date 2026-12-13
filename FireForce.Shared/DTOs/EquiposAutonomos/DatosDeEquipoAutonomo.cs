using System.ComponentModel.DataAnnotations;
using FireForce.Shared.Enums;
using FireForce.Shared.Extensions;

namespace FireForce.Shared.DTOs.EquiposAutonomos
{
    /// <summary>Códigos de los problemas de Equipos autónomos.</summary>
    public static class CodigosDeEquiposAutonomos
    {
        public const string NoEncontrado = "equipos-autonomos.no-encontrado";

        /// <summary>
        /// Las fechas de prueba hidráulica cambiaron (por un movimiento) mientras el formulario de
        /// edición estaba abierto: la pantalla vuelve a leerlas.
        /// </summary>
        public const string FechasCambiadas = "equipos-autonomos.fechas-cambiadas";

        /// <summary>El movimiento no se permite desde el estado actual del equipo.</summary>
        public const string MovimientoNoPermitido = "equipos-autonomos.movimiento-no-permitido";

        /// <summary>El equipo cambió de estado (por otro movimiento) desde que se abrió el formulario.</summary>
        public const string EstadoCambiado = "equipos-autonomos.estado-cambiado";

        /// <summary>Devolver al stock un equipo en prueba hidráulica pide la fecha de vencimiento nueva.</summary>
        public const string VencimientoObligatorio = "equipos-autonomos.vencimiento-obligatorio";

        /// <summary>La dependencia o la unidad elegida como destino ya no existe.</summary>
        public const string DestinoInexistente = "equipos-autonomos.destino-inexistente";

        /// <summary>La cuenta no tiene ficha de bombero, y el movimiento necesita un encargado.</summary>
        public const string SinFichaDeBombero = "equipos-autonomos.sin-ficha-de-bombero";
    }

    /// <summary>
    /// Lo que se carga de un equipo autónomo (equipo de respiración) al darlo de alta o al
    /// editarlo. Lo comparten el formulario y el servicio. El estado no se carga acá: cambia solo
    /// con un movimiento.
    /// </summary>
    public sealed class DatosDeEquipoAutonomo
    {
        [Required(ErrorMessage = "El número de serie es obligatorio.")]
        public string? NroSerie { get; set; }

        public string? NroTubo { get; set; }

        public string? Marca { get; set; }

        public string? Modelo { get; set; }

        public string? TipoMaterial { get; set; }

        public DateTime? UltimaFechaPruebaHidraulica { get; set; }

        [Required(ErrorMessage = "La fecha de vencimiento de la prueba hidráulica es obligatoria.")]
        public DateTime? FechaVencimientoPruebaHidraulica { get; set; }

        /// <summary>
        /// Solo al editar: las fechas de prueba hidráulica tal como estaban al abrir el formulario.
        /// Un movimiento las puede cambiar mientras tanto, y el servicio no guarda encima de ese
        /// cambio.
        /// </summary>
        public DateTime? UltimaFechaAlAbrir { get; set; }

        /// <inheritdoc cref="UltimaFechaAlAbrir"/>
        public DateTime? VencimientoAlAbrir { get; set; }
    }

    /// <summary>Una fila de la lista de equipos autónomos.</summary>
    /// <param name="AsignadoA">El destino del último movimiento, o "N/A" si no tiene.</param>
    public sealed record EquipoAutonomoParaLista(
        int Id,
        string NroSerie,
        string? Marca,
        string? Modelo,
        string? TipoMaterial,
        TipoEstadoEquipoAutonomo Estado,
        string AsignadoA)
    {
        public string EstadoParaMostrar => Estado.GetDisplayName();
    }
}
