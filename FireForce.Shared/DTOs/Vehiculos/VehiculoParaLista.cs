using FireForce.Shared.Enums;
using FireForce.Shared.Extensions;

namespace FireForce.Shared.DTOs.Vehiculos
{
    /// <summary>Una unidad, como la muestra la grilla de tarjetas.</summary>
    /// <param name="ImagenId">La foto de la unidad, si tiene.</param>
    public sealed record VehiculoParaLista(int Id, string NumeroMovil, TipoEstadoMovil Estado, bool EsEmbarcacion, int? ImagenId)
    {
        public string EstadoParaMostrar => Estado.GetDisplayName();
    }

    /// <summary>Los datos de una unidad para el formulario de edición, con su foto actual.</summary>
    public sealed record VehiculoParaEditar(DatosDeVehiculo Datos, int? ImagenId);

    /// <summary>La lectura completa de una unidad, para la ventana de detalles.</summary>
    /// <param name="EncargadoApellidoYNombre">El encargado, o <c>null</c> si la unidad no tiene.</param>
    public sealed record VehiculoDetalle(int Id, DatosDeVehiculo Datos, string? EncargadoApellidoYNombre, int? ImagenId)
    {
        public string TipoParaMostrar => Datos.EsEmbarcacion ? "Embarcación" : "Móvil";

        public string EstadoParaMostrar => Datos.Estado?.GetDisplayName() ?? string.Empty;
    }
}
