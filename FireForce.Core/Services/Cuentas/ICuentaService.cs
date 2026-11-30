using System.Security.Claims;
using FireForce.Data.Models.Usuarios;

namespace FireForce.Core.Services.Cuentas
{
    /// <summary>
    /// Reglas de las cuentas de usuario: quién es administrativo, cómo se enlaza una cuenta de
    /// Microsoft y cómo se crean las cuentas de las fichas de personal existentes.
    /// </summary>
    public interface ICuentaService
    {
        /// <summary>
        /// Indica si la cuenta es administrativa: tiene un rol administrativo o alguna de sus
        /// fichas es encargada de una dependencia o de un móvil.
        /// </summary>
        Task<bool> EsAdministrativoAsync(Usuario usuario);

        /// <summary>
        /// Busca (o enlaza por primera vez) la cuenta que corresponde a una identidad de Microsoft
        /// ya autenticada.
        /// </summary>
        Task<ResultadoIngresoMicrosoft> ResolverCuentaDeMicrosoftAsync(ClaimsPrincipal identidadMicrosoft);

        /// <summary>
        /// Crea las cuentas que falten para las fichas de personal y deja enlazada la cuenta de
        /// Microsoft de cada ficha. Es idempotente: se puede ejecutar en cada arranque.
        /// </summary>
        /// <returns>Cantidad de cuentas creadas.</returns>
        Task<int> SincronizarCuentasConFichasAsync(CancellationToken cancellationToken = default);
    }

    /// <summary>Resultado de resolver una identidad de Microsoft contra las cuentas del sistema.</summary>
    /// <param name="Usuario">La cuenta encontrada, o <c>null</c> si se rechazó el ingreso.</param>
    /// <param name="CodigoDeError">Código del motivo de rechazo (ver <see cref="ErroresDeIngreso"/>).</param>
    public record ResultadoIngresoMicrosoft(Usuario? Usuario, string? CodigoDeError)
    {
        public bool Exitoso => Usuario is not null;
    }

    /// <summary>
    /// Códigos de error del ingreso. Viajan en la URL en lugar del texto, para no reflejar en la
    /// página contenido arbitrario que venga en un parámetro.
    /// </summary>
    public static class ErroresDeIngreso
    {
        public const string MicrosoftFallo = "microsoft";
        public const string MicrosoftSinCuenta = "microsoft-sin-cuenta";
        public const string MicrosoftOtroTenant = "microsoft-otro-tenant";

        public static string? Mensaje(string? codigo) => codigo switch
        {
            MicrosoftFallo => "No se pudo completar el ingreso con Microsoft. Probá de nuevo.",
            MicrosoftSinCuenta => "Tu cuenta de Microsoft no está asociada a ninguna persona cargada en el sistema. Pedile a secretaría que revise tu ficha.",
            MicrosoftOtroTenant => "Esa cuenta de Microsoft no pertenece a la institución.",
            _ => null
        };
    }
}
