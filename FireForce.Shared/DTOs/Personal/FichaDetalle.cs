using FireForce.Shared.Enums;
using FireForce.Shared.Enums.Discriminadores;
using FireForce.Shared.Enums.Personal.Cobrador;
using FireForce.Shared.Enums.Personal.ComisionDirectiva;
using FireForce.Shared.Enums.Socios;
using FireForce.Shared.Extensions;

namespace FireForce.Shared.DTOs.Personal
{
    /// <summary>Códigos de los problemas de Personal.</summary>
    public static class CodigosDePersonal
    {
        public const string FichaNoEncontrada = "personal.ficha-no-encontrada";
    }

    /// <summary>
    /// Una ficha de personal, de solo lectura: los datos de la persona y lo propio de su ficha.
    /// Según <see cref="Tipo"/>, viene cargado uno de <see cref="Bombero"/>, <see cref="Comision"/>
    /// o <see cref="Cobrador"/>.
    /// </summary>
    public sealed record FichaDetalle
    {
        /// <summary>Identificador de la ficha.</summary>
        public required int Id { get; init; }

        public required TipoFicha Tipo { get; init; }

        public required string Nombre { get; init; }

        public required string Apellido { get; init; }

        public required int Documento { get; init; }

        public DateTime? FechaNacimiento { get; init; }

        public string? LugarNacimiento { get; init; }

        public string? Direccion { get; init; }

        public TipoSexo? Sexo { get; init; }

        public TipoGrupoSanguineo? GrupoSanguineo { get; init; }

        public string? TelefonoCelular { get; init; }

        public string? TelefonoLaboral { get; init; }

        public string? Email { get; init; }

        /// <summary>La foto de la persona, si tiene.</summary>
        public int? ImagenId { get; init; }

        /// <summary>Fecha en que se aceptó a la persona en esta ficha.</summary>
        public DateTime? FechaAceptacion { get; init; }

        public BomberoDetalle? Bombero { get; init; }

        public MiembroDeComisionDetalle? Comision { get; init; }

        public CobradorDetalle? Cobrador { get; init; }

        public string? SexoParaMostrar => Sexo?.GetDisplayName();

        public string? GrupoSanguineoParaMostrar => GrupoSanguineo?.GetDisplayName();
    }

    /// <summary>Lo propio de una ficha de bombero.</summary>
    public sealed record BomberoDetalle(
        int NumeroLegajo,
        TipoDotaciones Dotacion,
        EscalafonJerarquico Grado,
        EstadoBombero Estado,
        string? NumeroIoma,
        bool EsChofer,
        DateTime? VencimientoRegistro,
        int? Altura,
        int? Peso,
        string? NivelEstudios,
        string? Profesion,
        string? Observaciones)
    {
        public string DotacionParaMostrar => Dotacion.GetDisplayName();

        public string GradoParaMostrar => Grado.GetDisplayName();

        public string EstadoParaMostrar => Estado.GetDisplayName();
    }

    /// <summary>Lo propio de una ficha de comisión directiva.</summary>
    public sealed record MiembroDeComisionDetalle(GradoComisionDirectiva Grado, EstadoComisionDirectiva Estado)
    {
        public string GradoParaMostrar => Grado.GetDisplayName();

        public string EstadoParaMostrar => Estado.GetDisplayName();
    }

    /// <summary>Lo propio de una ficha de cobrador.</summary>
    public sealed record CobradorDetalle(Zona Zonas, EstadoCobrador Estado)
    {
        public string ZonasParaMostrar => ZonasDeCobrador.ParaMostrar(Zonas);

        public string EstadoParaMostrar => Estado.GetDisplayName();
    }
}
