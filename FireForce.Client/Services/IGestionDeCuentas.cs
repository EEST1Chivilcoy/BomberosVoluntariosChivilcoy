using System.Security.Claims;

namespace FireForce.Client.Services
{
    /// <summary>
    /// Administración de las cuentas de usuario desde la pantalla de Cuentas: restablecer la
    /// contraseña o el segundo factor, desbloquear y asignar roles.
    /// </summary>
    /// <remarks>
    /// Todas las operaciones reciben a quién las ejecuta y vuelven a validar sus permisos: no
    /// alcanza con que la pantalla esté protegida. La regla central es que <b>solo un
    /// administrador puede tocar una cuenta que tiene roles</b>; si secretaría pudiera restablecer
    /// la contraseña de un administrador, podría entrar como él.
    /// </remarks>
    public interface IGestionDeCuentas
    {
        Task<IReadOnlyList<CuentaResumen>> ListarAsync();

        /// <summary>
        /// Genera una contraseña temporal para la cuenta. La persona tiene que cambiarla en su
        /// próximo ingreso. La contraseña se devuelve una sola vez, para entregársela.
        /// </summary>
        Task<ResultadoDeCuenta> RestablecerContrasenaAsync(ClaimsPrincipal actor, int usuarioId);

        /// <summary>
        /// Quita la app de autenticación de la cuenta (por ejemplo, si perdió el celular). Si la
        /// cuenta es administrativa, la vuelve a configurar en su próximo ingreso.
        /// </summary>
        Task<ResultadoDeCuenta> RestablecerSegundoFactorAsync(ClaimsPrincipal actor, int usuarioId);

        /// <summary>Levanta el bloqueo por intentos fallidos.</summary>
        Task<ResultadoDeCuenta> DesbloquearAsync(ClaimsPrincipal actor, int usuarioId);

        /// <summary>Reemplaza los roles de la cuenta. Solo lo puede hacer un administrador.</summary>
        Task<ResultadoDeCuenta> CambiarRolesAsync(ClaimsPrincipal actor, int usuarioId, IReadOnlyCollection<string> roles);

        /// <summary>
        /// Crea las cuentas que falten para las fichas de personal. Se llama después de un alta.
        /// </summary>
        /// <summary>
        /// Nombre de la cuenta que ya ingresa con ese documento, o <c>null</c> si no hay ninguna.
        /// Sirve para avisar, al dar de alta una ficha, que va a quedar en una cuenta existente:
        /// está bien si es la misma persona (un ex bombero que integra la comisión) y es un error
        /// si el documento se tipeó mal.
        /// </summary>
        Task<string?> NombreDeCuentaConDocumentoAsync(int documento);

        Task CrearCuentasFaltantesAsync();

        /// <summary>
        /// Lleva a la cuenta los cambios hechos en una ficha: el nombre para mostrar y, si cambió
        /// el documento, el nombre de usuario (que es el DNI). Si la cuenta tiene otras fichas, les
        /// corrige el documento también: son la misma persona. Se llama después de editar personal.
        /// </summary>
        /// <returns>
        /// Si falla, la ficha ya está guardada: el error explica qué quedó sin actualizar y hay
        /// que mostrárselo a quien editó.
        /// </returns>
        Task<ResultadoDeCuenta> ActualizarCuentaDeFichaAsync(int personaId);
    }

    /// <summary>Una cuenta, como se ve en la pantalla de Cuentas.</summary>
    /// <param name="NombreDeUsuario">Con qué ingresa: el DNI, o el correo si no tiene ficha.</param>
    /// <param name="Fichas">Descripción de cada ficha de personal de la cuenta.</param>
    /// <param name="EsAdministrativa">Tiene un rol administrativo o es encargada de una dependencia o de un móvil.</param>
    public record CuentaResumen(
        int Id,
        string NombreDeUsuario,
        string Nombre,
        IReadOnlyList<string> Fichas,
        IReadOnlyList<string> Roles,
        bool TieneContrasena,
        bool DebeCambiarContrasena,
        bool TieneSegundoFactor,
        bool Bloqueada,
        bool EnlazadaConMicrosoft,
        bool EsAdministrativa);

    /// <summary>Resultado de una operación sobre una cuenta.</summary>
    /// <param name="ContrasenaTemporal">Solo al restablecer la contraseña: la que hay que entregarle a la persona.</param>
    public record ResultadoDeCuenta(bool Exitoso, string? Error = null, string? ContrasenaTemporal = null)
    {
        public static ResultadoDeCuenta Ok(string? contrasenaTemporal = null) => new(true, null, contrasenaTemporal);
        public static ResultadoDeCuenta Fallo(string error) => new(false, error);
    }
}
