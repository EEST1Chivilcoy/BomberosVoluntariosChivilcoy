using FireForce.Shared.Enums;
using FireForce.Shared.Enums.Discriminadores;
using FireForce.Shared.Extensions;

namespace FireForce.Shared.DTOs.Salidas
{
    /// <summary>Una salida, con lo que muestra la lista de Salidas.</summary>
    public sealed record SalidaParaLista
    {
        public int Id { get; init; }
        public int NumeroParte { get; init; }
        public int AnioNumeroParte { get; init; }
        public TipoDeEmergencia TipoEmergencia { get; init; }
        public string? Descripcion { get; init; }
        public string? Direccion { get; init; }
        public DateTime HoraSalida { get; init; }
        public double? Latitud { get; init; }
        public double? Longitud { get; init; }

        public string Numero => $"{NumeroParte}/{AnioNumeroParte}";
        public string TipoParaMostrar => TipoEmergencia.GetDisplayName();
    }

    /// <summary>El año y el número de parte que identifican una salida.</summary>
    public sealed record NumeroDeParte(int Anio, int Numero);

    /// <summary>Un bombero, para los selectores del formulario de una salida.</summary>
    public sealed record BomberoParaSalida(int Id, int NumeroLegajo, string Nombre, string Apellido, EscalafonJerarquico Grado, bool EsChofer)
    {
        public string ApellidoYNombre => $"{Apellido}, {Nombre}";
    }

    /// <summary>Un móvil activo, para el selector de unidades de una salida.</summary>
    public sealed record MovilParaSalida(int Id, string NumeroMovil, int? Kilometraje);

    /// <summary>Una fuerza interviniente, para el selector de fuerzas.</summary>
    public sealed record FuerzaParaSalida(int Id, string Nombre);

    /// <summary>Lo que necesita el formulario de una salida para llenar sus selectores.</summary>
    public sealed record OpcionesDeSalida(
        IReadOnlyList<BomberoParaSalida> Bomberos,
        IReadOnlyList<MovilParaSalida> Moviles,
        IReadOnlyList<FuerzaParaSalida> Fuerzas);
}
