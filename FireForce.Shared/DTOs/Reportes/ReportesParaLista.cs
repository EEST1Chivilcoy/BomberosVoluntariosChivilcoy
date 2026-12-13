using FireForce.Shared.Enums;
using FireForce.Shared.Extensions;

namespace FireForce.Shared.DTOs.Reportes
{
    /// <summary>Un bombero chofer, con lo que muestra el reporte de choferes.</summary>
    /// <param name="Dotacion">El número de la dotación, como lo mostraba la pantalla.</param>
    public sealed record ChoferParaReporte(
        int NumeroLegajo,
        string Nombre,
        string Apellido,
        int Dotacion,
        DateTime? VencimientoRegistro,
        string? TelefonoCel,
        string? TelefonoLaboral);

    /// <summary>
    /// Filtro del reporte de choferes: los que tienen el registro vencido o por vencer entre dos
    /// fechas, inclusive. Sin fechas, todos los choferes.
    /// </summary>
    public sealed record FiltroDeChoferes(DateOnly? VencimientoDesde = null, DateOnly? VencimientoHasta = null);

    /// <summary>Un bombero, con lo que muestra el historial de bomberos.</summary>
    public sealed record BomberoParaHistorial(
        int NumeroLegajo,
        string Nombre,
        string Apellido,
        EscalafonJerarquico Grado,
        string? Direccion,
        string? TelefonoCel,
        string? TelefonoLaboral,
        string? Email)
    {
        public string NombreYApellido => $"{Nombre} {Apellido}";

        public string GradoParaMostrar => Grado.GetDisplayName();
    }

    /// <summary>Un móvil en una salida, con lo que muestra el historial de móviles.</summary>
    public sealed record MovilEnSalidaParaHistorial(string NumeroMovil, int KmLlegada, bool CargoCombustible)
    {
        public string CargoCombustibleParaMostrar => CargoCombustible ? "Sí" : "No";
    }
}
