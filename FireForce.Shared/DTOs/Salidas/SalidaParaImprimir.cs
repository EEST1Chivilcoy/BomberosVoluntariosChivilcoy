using System.Globalization;
using FireForce.Shared.Enums;

namespace FireForce.Shared.DTOs.Salidas
{
    /// <summary>Lo que muestra la planilla de intervención impresa de una salida.</summary>
    public sealed class SalidaParaImprimir
    {
        public int NumeroParte { get; init; }
        public int AnioSalida { get; init; }
        public DateTime Fecha { get; init; }
        public string? DetallesSalida { get; init; }
        public string? AvisadoPor { get; init; }
        public string? TipoServicio { get; init; }
        public string? HoraSalida { get; init; }
        public string? HoraLlegada { get; init; }
        public string? NombreConfecciono { get; init; }
        public string? ApellidoConfecciono { get; init; }
        public string? ConfeccionoRango { get; init; }
        public string? GraduadoNombre { get; init; }
        public string? GraduadoApellido { get; init; }
        public string? GraduadoRango { get; init; }
        public string? Recepcionista { get; init; }
        public TipoCausaIncendio? Causa { get; init; }
        public TipoZona Zona { get; init; }
        public string? Lugar { get; init; }
        public string? Direccion { get; init; }
        public string? TipoSalida { get; init; }
        public TipoIncendioTecho? TipoTecho { get; init; }
        public TipoIncendioAbertura? TipoAbertura { get; init; }
        public string? CantidadPisos { get; init; }
        public string? CantidadPisosAfectados { get; init; }
        public string? SeguroPoliza { get; init; }
        public string? SeguroCompania { get; init; }
        public string? CantidadDeSuperficie { get; init; }
        public string? UnidadDeSuperficie { get; init; }

        public List<MovilParaImprimir> Moviles { get; init; } = new();
        public List<BomberoParaImprimir> Bomberos { get; init; } = new();
        public List<DamnificadoParaImprimir> Damnificados { get; init; } = new();

        public string FechaImprimir => Fecha.ToString("d");

        public string DiaDeLaSemana
        {
            get
            {
                var dia = Fecha.ToString("dddd", new CultureInfo("es-ES"));
                return char.ToUpper(dia[0]) + dia.Substring(1);
            }
        }

        public string Confecciono => ApellidoConfecciono + ", " + NombreConfecciono;

        public string GraduadoCargo => ApellidoConfecciono + ", " + GraduadoNombre;

        public string? SuperficieTotal =>
            string.IsNullOrEmpty(CantidadDeSuperficie) || string.IsNullOrEmpty(UnidadDeSuperficie)
                ? null
                : $"{CantidadDeSuperficie} {UnidadDeSuperficie}";
    }

    public sealed record MovilParaImprimir(int MovilId, string? NumeroMovil, int KmLlegada, string Chofer);

    public sealed record BomberoParaImprimir(EscalafonJerarquico Grado, string? Apellido, string? Nombre, int? MovilId);

    public sealed record DamnificadoParaImprimir(string? Apellido, string? Nombre, int? Documento, TipoSexo? Sexo, int? Edad, TipoDamnificado? Estado);
}
