using FireForce.Shared.Enums.Discriminadores;

namespace FireForce.Shared.Services
{
    /// <summary>
    /// Dice quién está usando el sistema, sin importar si entró con DNI y contraseña o con
    /// Microsoft. Es la única fuente para registrar la autoría de una acción.
    /// </summary>
    public interface IUsuarioActual
    {
        /// <summary>
        /// Devuelve los datos de la cuenta con sesión iniciada, o <c>null</c> si no hay sesión.
        /// </summary>
        Task<DatosDeUsuarioActual?> ObtenerAsync();
    }

    /// <summary>Una ficha de personal que pertenece a la cuenta con sesión iniciada.</summary>
    /// <param name="DeBaja">Solo aplica a bomberos: <c>true</c> si está dado de baja.</param>
    public record FichaDeUsuario(int FichaId, TipoFicha Tipo, string NombreCompleto, bool DeBaja);

    /// <summary>Datos de la cuenta con sesión iniciada.</summary>
    /// <param name="MetodoDeIngreso">Cómo inició la sesión: <c>pwd</c> (contraseña) o <c>Microsoft</c>.</param>
    /// <param name="ConSegundoFactor">Si el ingreso incluyó un segundo factor (app de autenticación o el de Microsoft).</param>
    public record DatosDeUsuarioActual(
        int UsuarioId,
        string NombreParaMostrar,
        bool EsAdministrativo,
        string? MetodoDeIngreso,
        bool ConSegundoFactor,
        IReadOnlyList<string> Roles,
        IReadOnlyList<FichaDeUsuario> Fichas)
    {
        /// <summary>
        /// La ficha de bombero de la cuenta, si tiene: se prefiere la que no está de baja. Un ex
        /// bombero que integra la comisión conserva su ficha de bombero dada de baja.
        /// </summary>
        public FichaDeUsuario? FichaDeBombero =>
            Fichas.Where(f => f.Tipo == TipoFicha.Bombero).OrderBy(f => f.DeBaja).FirstOrDefault();
    }
}
