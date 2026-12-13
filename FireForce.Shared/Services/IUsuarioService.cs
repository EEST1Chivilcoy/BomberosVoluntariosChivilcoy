using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using FireForce.Shared.Enums;
using FireForce.Shared.Enums.Discriminadores;
using FireForce.Shared.Enums.Personal.Cobrador;
using FireForce.Shared.Enums.Personal.ComisionDirectiva;
using FireForce.Shared.Enums.Socios;
using FireForce.Shared.Resultados;

namespace FireForce.Shared.Services
{
    /// <summary>Códigos de los problemas de Usuarios.</summary>
    public static class CodigosDeUsuarios
    {
        public const string SinPermiso = "usuarios.sin-permiso";
        public const string NoEncontrado = "usuarios.no-encontrado";
        public const string DocumentoRepetido = "usuarios.documento-repetido";
        public const string LegajoRepetido = "usuarios.legajo-repetido";
        public const string FotoInvalida = "usuarios.foto-invalida";
        public const string FichaInvalida = "usuarios.ficha-invalida";
        public const string CorreoInvalido = "usuarios.correo-invalido";
        public const string CorreoRepetido = "usuarios.correo-repetido";
        public const string Deshabilitado = "usuarios.deshabilitado";
        public const string PropioUsuario = "usuarios.propio-usuario";
        public const string RolInexistente = "usuarios.rol-inexistente";
        public const string Cuenta = "usuarios.cuenta";
    }

    /// <summary>
    /// Gestión de usuarios: las personas del sistema, su acceso y sus fichas de personal.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Es el único lugar donde se cargan y modifican personas y fichas. Nada se crea ni se enlaza
    /// solo: todo lo hace un administrador desde la pantalla Usuarios.
    /// </para>
    /// <para>
    /// Cada operación recibe a quien la pide y comprueba en la base que sea administrador: no se
    /// confía en los roles de su sesión, porque una pestaña abierta conserva los que tenía al
    /// abrirse. También valida los datos, aunque la pantalla ya lo haya hecho.
    /// </para>
    /// </remarks>
    public interface IUsuarioService
    {
        Task<IReadOnlyList<UsuarioResumen>> ListarAsync(ClaimsPrincipal actor);

        /// <returns>El usuario, o <c>null</c> si no existe o quien lo pide no puede verlo.</returns>
        Task<UsuarioDetalle?> ObtenerAsync(ClaimsPrincipal actor, int usuarioId);

        /// <summary>Identificador del usuario dueño de una ficha, o <c>null</c> si la ficha no existe.</summary>
        Task<int?> UsuarioDeLaFichaAsync(int fichaId);

        // --- Persona ---

        /// <returns>En el valor, el identificador del usuario creado.</returns>
        Task<Resultado<int>> CrearAsync(ClaimsPrincipal actor, DatosPersonales datos);

        Task<Resultado<int>> ActualizarDatosPersonalesAsync(ClaimsPrincipal actor, int usuarioId, DatosPersonales datos);

        Task<Resultado<int>> GuardarFotoAsync(ClaimsPrincipal actor, int usuarioId, string nombreImagen, string tipoImagen, string base64);

        // --- Fichas ---

        Task<Resultado<int>> GuardarFichaDeBomberoAsync(ClaimsPrincipal actor, int usuarioId, DatosDeBombero datos);

        Task<Resultado<int>> GuardarFichaDeCobradorAsync(ClaimsPrincipal actor, int usuarioId, DatosDeCobrador datos);

        Task<Resultado<int>> GuardarFichaDeComisionAsync(ClaimsPrincipal actor, int usuarioId, DatosDeComision datos);

        // --- Acceso ---

        /// <summary>
        /// Carga, cambia o quita el correo institucional. Cambiarlo o quitarlo desenlaza la
        /// identidad de Microsoft que el usuario tuviera: la próxima vez entra quien tenga el
        /// correo nuevo.
        /// </summary>
        Task<Resultado<int>> CambiarCorreoInstitucionalAsync(ClaimsPrincipal actor, int usuarioId, string? correo);

        /// <summary>Quita el enlace con Microsoft sin tocar el correo: el próximo ingreso lo vuelve a enlazar.</summary>
        Task<Resultado<int>> DesenlazarMicrosoftAsync(ClaimsPrincipal actor, int usuarioId);

        /// <returns>En el valor, la contraseña temporal para entregarle a la persona.</returns>
        Task<Resultado<string>> RestablecerContrasenaAsync(ClaimsPrincipal actor, int usuarioId);

        Task<Resultado<int>> QuitarSegundoFactorAsync(ClaimsPrincipal actor, int usuarioId);

        Task<Resultado<int>> DesbloquearAsync(ClaimsPrincipal actor, int usuarioId);

        /// <summary>
        /// Un usuario deshabilitado no puede volver a ingresar de ninguna forma. Las pestañas que
        /// ya tenía abiertas siguen funcionando hasta que las cierra o las recarga.
        /// </summary>
        Task<Resultado<int>> CambiarHabilitacionAsync(ClaimsPrincipal actor, int usuarioId, bool habilitado);

        Task<Resultado<int>> CambiarRolesAsync(ClaimsPrincipal actor, int usuarioId, IReadOnlyCollection<string> roles);
    }

    /// <summary>Fila del listado de usuarios.</summary>
    public record UsuarioResumen(
        int Id,
        int Documento,
        string Nombre,
        string Apellido,
        IReadOnlyList<TipoFicha> Fichas,
        IReadOnlyList<string> Roles,
        EstadoDeAcceso Acceso);

    /// <summary>Con qué puede ingresar un usuario y en qué estado está su acceso.</summary>
    public record EstadoDeAcceso(
        string? CorreoInstitucional,
        bool EnlazadoConMicrosoft,
        bool TieneContrasena,
        bool DebeCambiarContrasena,
        bool TieneSegundoFactor,
        bool Bloqueado,
        bool Deshabilitado,
        bool EsAdministrativo)
    {
        /// <summary>Tiene alguna forma de entrar: contraseña, o correo institucional para Microsoft.</summary>
        public bool PuedeIngresar => !Deshabilitado && (TieneContrasena || EnlazadoConMicrosoft || CorreoInstitucional is not null);
    }

    /// <summary>Un usuario completo, para la pantalla de edición.</summary>
    public record UsuarioDetalle(
        int Id,
        DatosPersonales Datos,
        string? UrlDeFoto,
        IReadOnlyList<string> Roles,
        EstadoDeAcceso Acceso,
        DatosDeBombero? Bombero,
        DatosDeCobrador? Cobrador,
        DatosDeComision? Comision)
    {
        public string NombreCompleto => $"{Datos.Nombre} {Datos.Apellido}".Trim();
    }

    /// <summary>
    /// Datos de la persona. Es el modelo del formulario y también lo que valida el servicio: las
    /// reglas están una sola vez, acá.
    /// </summary>
    public class DatosPersonales
    {
        [Required(ErrorMessage = "Ingresá el nombre.")]
        [StringLength(255, ErrorMessage = "El nombre no puede superar los 255 caracteres.")]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingresá el apellido.")]
        [StringLength(255, ErrorMessage = "El apellido no puede superar los 255 caracteres.")]
        public string Apellido { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingresá el documento.")]
        [Range(1000000, 99999999, ErrorMessage = "El documento tiene que tener 7 u 8 dígitos.")]
        public int? Documento { get; set; }

        [EnumDataType(typeof(TipoSexo), ErrorMessage = "El sexo elegido no existe.")]
        public TipoSexo? Sexo { get; set; }

        public DateTime? FechaNacimiento { get; set; }

        [StringLength(255, ErrorMessage = "El lugar de nacimiento no puede superar los 255 caracteres.")]
        public string? LugarNacimiento { get; set; }

        [StringLength(255, ErrorMessage = "La dirección no puede superar los 255 caracteres.")]
        public string? Direccion { get; set; }

        [EnumDataType(typeof(TipoGrupoSanguineo), ErrorMessage = "El grupo sanguíneo elegido no existe.")]
        public TipoGrupoSanguineo? GrupoSanguineo { get; set; }

        [StringLength(255, ErrorMessage = "El teléfono no puede superar los 255 caracteres.")]
        [Phone(ErrorMessage = "El teléfono celular no tiene un formato válido.")]
        public string? TelefonoCelular { get; set; }

        [StringLength(255, ErrorMessage = "El teléfono no puede superar los 255 caracteres.")]
        [Phone(ErrorMessage = "El teléfono laboral no tiene un formato válido.")]
        public string? TelefonoLaboral { get; set; }

        [StringLength(255, ErrorMessage = "El correo no puede superar los 255 caracteres.")]
        [EmailAddress(ErrorMessage = "El correo de contacto no tiene un formato válido.")]
        public string? CorreoDeContacto { get; set; }
    }

    /// <summary>Datos propios de la ficha de bombero.</summary>
    public class DatosDeBombero
    {
        /// <summary>Identificador de la ficha; <c>null</c> cuando todavía no existe.</summary>
        public int? FichaId { get; set; }

        [Required(ErrorMessage = "Ingresá el número de legajo.")]
        [Range(1, int.MaxValue, ErrorMessage = "El número de legajo tiene que ser mayor que cero.")]
        public int? NumeroLegajo { get; set; }

        /// <summary>
        /// Grado actual, solo para mostrar: al guardar la ficha no se toma en cuenta. Toda ficha nace
        /// con el grado más bajo y el grado cambia únicamente con un ascenso (<c>IAscensoService</c>).
        /// </summary>
        public EscalafonJerarquico? Grado { get; set; }

        [Required(ErrorMessage = "Elegí la dotación.")]
        [EnumDataType(typeof(TipoDotaciones), ErrorMessage = "La dotación elegida no existe.")]
        public TipoDotaciones? Dotacion { get; set; }

        [Required(ErrorMessage = "Elegí el estado.")]
        [EnumDataType(typeof(EstadoBombero), ErrorMessage = "El estado elegido no existe.")]
        public EstadoBombero? Estado { get; set; } = EstadoBombero.CuerpoActivo;

        public DateTime? FechaAceptacion { get; set; }

        [StringLength(255, ErrorMessage = "La profesión no puede superar los 255 caracteres.")]
        public string? Profesion { get; set; }

        [StringLength(255, ErrorMessage = "El nivel de estudios no puede superar los 255 caracteres.")]
        public string? NivelEstudios { get; set; }

        [StringLength(255, ErrorMessage = "El número de IOMA no puede superar los 255 caracteres.")]
        public string? NumeroIoma { get; set; }

        [Range(50, 250, ErrorMessage = "La altura va en centímetros, entre 50 y 250.")]
        public int? Altura { get; set; }

        [Range(20, 300, ErrorMessage = "El peso va en kilos, entre 20 y 300.")]
        public int? Peso { get; set; }

        public bool Chofer { get; set; }

        public DateTime? VencimientoRegistro { get; set; }

        public string? Observaciones { get; set; }
    }

    /// <summary>Datos propios de la ficha de cobrador.</summary>
    public class DatosDeCobrador
    {
        /// <inheritdoc cref="DatosDeBombero.FichaId"/>
        public int? FichaId { get; set; }

        [Required(ErrorMessage = "Elegí el estado.")]
        [EnumDataType(typeof(EstadoCobrador), ErrorMessage = "El estado elegido no existe.")]
        public EstadoCobrador? Estado { get; set; } = EstadoCobrador.Activo;

        public Zona ZonasAsignadas { get; set; } = Zona.Ninguna;

        public DateTime? FechaAceptacion { get; set; }
    }

    /// <summary>Datos propios de la ficha de miembro de la comisión directiva.</summary>
    public class DatosDeComision
    {
        /// <inheritdoc cref="DatosDeBombero.FichaId"/>
        public int? FichaId { get; set; }

        [Required(ErrorMessage = "Elegí el cargo.")]
        [EnumDataType(typeof(GradoComisionDirectiva), ErrorMessage = "El cargo elegido no existe.")]
        public GradoComisionDirectiva? Grado { get; set; }

        [Required(ErrorMessage = "Elegí el estado.")]
        [EnumDataType(typeof(EstadoComisionDirectiva), ErrorMessage = "El estado elegido no existe.")]
        public EstadoComisionDirectiva? Estado { get; set; } = EstadoComisionDirectiva.Activo;

        public DateTime? FechaAceptacion { get; set; }
    }
}
