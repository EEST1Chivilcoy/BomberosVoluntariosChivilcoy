using FireForce.Shared.Enums;
using FireForce.Shared.Enums.Personal.Cobrador;
using FireForce.Shared.Enums.Personal.ComisionDirectiva;
using FireForce.Shared.Enums.Socios;
using FireForce.Shared.Extensions;

namespace FireForce.Shared.DTOs.Personal
{
    /// <summary>Un bombero, como lo muestra la lista de Personal.</summary>
    /// <param name="Id">Identificador de la ficha de bombero.</param>
    /// <param name="ImagenId">La foto de la persona, si tiene.</param>
    public sealed record BomberoParaLista(
        int Id,
        int NumeroLegajo,
        string Nombre,
        string Apellido,
        EscalafonJerarquico Grado,
        EstadoBombero Estado,
        int? ImagenId)
    {
        public string ApellidoYNombre => $"{Apellido}, {Nombre}";

        public string GradoParaMostrar => Grado.GetDisplayName();

        public string EstadoParaMostrar => Estado.GetDisplayName();
    }

    /// <summary>Un miembro de la comisión directiva, como lo muestra la lista de Personal.</summary>
    /// <param name="Id">Identificador de la ficha de comisión directiva.</param>
    /// <param name="ImagenId">La foto de la persona, si tiene.</param>
    public sealed record MiembroDeComisionParaLista(
        int Id,
        int Documento,
        string Nombre,
        string Apellido,
        GradoComisionDirectiva Grado,
        EstadoComisionDirectiva Estado,
        int? ImagenId)
    {
        public string ApellidoYNombre => $"{Apellido}, {Nombre}";

        public string GradoParaMostrar => Grado.GetDisplayName();

        public string EstadoParaMostrar => Estado.GetDisplayName();
    }

    /// <summary>Un cobrador, como lo muestra la lista de Personal.</summary>
    /// <param name="Id">Identificador de la ficha de cobrador.</param>
    /// <param name="Zonas">Las zonas asignadas, combinadas como banderas.</param>
    /// <param name="ImagenId">La foto de la persona, si tiene.</param>
    public sealed record CobradorParaLista(
        int Id,
        int Documento,
        string Nombre,
        string Apellido,
        Zona Zonas,
        EstadoCobrador Estado,
        int? ImagenId)
    {
        public string ApellidoYNombre => $"{Apellido}, {Nombre}";

        public string ZonasParaMostrar => ZonasDeCobrador.ParaMostrar(Zonas);

        public string EstadoParaMostrar => Estado.GetDisplayName();
    }

    /// <summary>El texto de las zonas de un cobrador.</summary>
    public static class ZonasDeCobrador
    {
        /// <summary>Las zonas separadas por coma, o "Ninguna".</summary>
        public static string ParaMostrar(Zona zonas)
        {
            if (zonas == Zona.Ninguna)
                return "Ninguna";

            return string.Join(", ", Enum.GetValues<Zona>()
                .Where(z => z != Zona.Ninguna && zonas.HasFlag(z))
                .Select(z => z.GetDisplayName()));
        }
    }
}
