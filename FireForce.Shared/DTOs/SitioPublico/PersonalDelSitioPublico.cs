namespace FireForce.Shared.DTOs.SitioPublico
{
    /// <summary>
    /// Una persona como la muestra la página pública Cuerpo activo. Viaja al navegador de
    /// cualquiera, sin sesión: lleva solo lo que se muestra.
    /// </summary>
    /// <param name="Nombre">Nombre y apellido.</param>
    /// <param name="Rango">La jerarquía, como texto.</param>
    /// <param name="Grupo">El grupo en el que se muestra (Jefatura, Oficiales, Mesa directiva…).</param>
    /// <param name="Orden">Orden del grupo y de la persona: el número de su jerarquía.</param>
    /// <param name="AniosDeServicio">
    /// Años desde su aceptación. <c>null</c> si no se muestra: sin fecha de ingreso cargada, o en
    /// la comisión directiva.
    /// </param>
    /// <param name="FotoId">La foto, que se pide a la dirección pública de imágenes.</param>
    public sealed record PersonaDelSitioPublico(
        string Nombre,
        string Rango,
        string Grupo,
        int Orden,
        int? AniosDeServicio,
        int? FotoId);

    /// <summary>Las cuatro listas de la página pública Cuerpo activo, ya ordenadas.</summary>
    /// <param name="Aspirantes">
    /// Los aspirantes del cuerpo activo. También figuran en <paramref name="CuerpoActivo"/>, como
    /// mostraba la página.
    /// </param>
    public sealed record PersonalDelSitioPublico(
        IReadOnlyList<PersonaDelSitioPublico> CuerpoActivo,
        IReadOnlyList<PersonaDelSitioPublico> Reserva,
        IReadOnlyList<PersonaDelSitioPublico> ComisionDirectiva,
        IReadOnlyList<PersonaDelSitioPublico> Aspirantes);
}
