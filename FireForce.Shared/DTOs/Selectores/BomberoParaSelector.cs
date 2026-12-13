using FireForce.Shared.Enums;

namespace FireForce.Shared.DTOs.Selectores
{
    /// <summary>Un bombero, con lo necesario para elegirlo en un <c>Select</c>.</summary>
    /// <param name="Id">Identificador de la ficha de bombero.</param>
    public sealed record BomberoParaSelector(
        int Id,
        int NumeroLegajo,
        string Nombre,
        string Apellido,
        EscalafonJerarquico Grado,
        EstadoBombero Estado)
    {
        public string ApellidoYNombre => $"{Apellido}, {Nombre}";

        public string NombreYApellido => $"{Nombre} {Apellido}";
    }
}
