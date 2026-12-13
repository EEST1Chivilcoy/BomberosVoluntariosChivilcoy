using FireForce.Shared.DTOs.Personal;
using FireForce.Shared.Enums;
using FireForce.Shared.Enums.Personal.Cobrador;
using FireForce.Shared.Enums.Personal.ComisionDirectiva;
using FireForce.Shared.Resultados;

namespace FireForce.Shared.Services
{
    /// <summary>
    /// Las listas de consulta del personal: bomberos, comisión directiva y cobradores. Las fichas
    /// se cargan y se modifican en Usuarios.
    /// </summary>
    /// <remarks>
    /// <para>
    /// La <c>busqueda</c> de las listas es opcional. Un número busca el legajo (bomberos) o el
    /// documento (comisión y cobradores) exacto. Un texto busca en el nombre y el apellido, sin
    /// distinguir mayúsculas ni acentos, y en la jerarquía (bomberos y comisión).
    /// </para>
    /// </remarks>
    public interface IPersonalService
    {
        /// <summary>
        /// Los bomberos en <paramref name="estado"/>, de la jerarquía más alta a la más baja. En la
        /// misma jerarquía, primero los que no tienen ascensos cargados y después por la fecha de
        /// su último ascenso; a igual fecha, el de ingreso más reciente. Es el orden que tenía la
        /// pantalla.
        /// </summary>
        Task<IReadOnlyList<BomberoParaLista>> ObtenerBomberosAsync(EstadoBombero estado, string? busqueda = null);

        /// <summary>Los miembros de la comisión directiva en <paramref name="estado"/>, por jerarquía.</summary>
        Task<IReadOnlyList<MiembroDeComisionParaLista>> ObtenerMiembrosDeComisionAsync(EstadoComisionDirectiva estado, string? busqueda = null);

        /// <summary>Los cobradores en <paramref name="estado"/>, por apellido y nombre.</summary>
        Task<IReadOnlyList<CobradorParaLista>> ObtenerCobradoresAsync(EstadoCobrador estado, string? busqueda = null);

        /// <summary>
        /// Una ficha con los datos de su persona. <see cref="CodigosDePersonal.FichaNoEncontrada"/>
        /// si no existe.
        /// </summary>
        Task<Resultado<FichaDetalle>> ObtenerDetalleAsync(int fichaId);
    }
}
