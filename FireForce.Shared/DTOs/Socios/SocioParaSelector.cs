namespace FireForce.Shared.DTOs.Socios
{
    /// <summary>Un socio, para elegirlo en un <c>Select</c> (por ejemplo, al cargar un pago).</summary>
    public sealed record SocioParaSelector(int Id, int NroSocio, string? Nombre, string? Apellido)
    {
        public string ParaMostrar => $"{Nombre} {Apellido} - (Nº {NroSocio})".Replace("  ", " ");
    }
}
