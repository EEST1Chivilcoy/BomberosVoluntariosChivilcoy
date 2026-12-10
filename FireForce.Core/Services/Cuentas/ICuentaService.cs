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
        /// Busca el usuario que corresponde a una identidad de Microsoft ya autenticada. Si la
        /// identidad todavía no está enlazada, la enlaza al usuario que tenga cargado ese correo
        /// institucional. No crea usuarios ni asigna roles.
        /// </summary>
        Task<ResultadoIngresoMicrosoft> ResolverCuentaDeMicrosoftAsync(ClaimsPrincipal identidadMicrosoft);

        /// <summary>Crea los roles del sistema si todavía no existen.</summary>
        Task AsegurarRolesAsync();

        /// <summary>
        /// Si el sistema no tiene ningún administrador, le da el rol a la persona indicada en la
        /// configuración <c>Login:AdministradorInicial</c> (por documento, por correo
        /// institucional, o los dos), creándola si no existe. Con un administrador cargado no
        /// hace nada.
        /// </summary>
        Task AsegurarAdministradorInicialAsync();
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
        public const string UsuarioBloqueado = "usuario-bloqueado";

        public static string? Mensaje(string? codigo) => codigo switch
        {
            MicrosoftFallo => "No se pudo completar el ingreso con Microsoft. Probá de nuevo.",
            MicrosoftSinCuenta => "Tu cuenta de Microsoft no está habilitada para ingresar al sistema. Pedile a un administrador que cargue tu correo institucional en tu usuario.",
            MicrosoftOtroTenant => "Esa cuenta de Microsoft no pertenece a la institución.",
            UsuarioBloqueado => "Tu usuario está bloqueado o deshabilitado. Consultá con un administrador.",
            _ => null
        };
    }
}
