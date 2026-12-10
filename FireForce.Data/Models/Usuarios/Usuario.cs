using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using FireForce.Data.Models.Imagenes;
using FireForce.Data.Models.Fichas;
using FireForce.Data.Models.Fichas.Componentes;
using FireForce.Data.Models.Vehiculos;
using FireForce.Shared.Enums;
using Microsoft.AspNetCore.Identity;

namespace FireForce.Data.Models.Usuarios
{
    /// <summary>
    /// Una persona del sistema: sus datos personales, que se cargan una sola vez, y su acceso
    /// (ASP.NET Core Identity).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Lo que la persona es dentro de la institución se expresa con sus <see cref="Fichas"/>:
    /// bombero, cobrador, miembro de la comisión directiva. Puede tener varias (un ex bombero que
    /// integra la comisión) o ninguna (quien administra el sistema sin ser personal del cuartel).
    /// Los datos propios de cada rol viven en la ficha; los de la persona, acá.
    /// </para>
    /// <para>
    /// Tener usuario no da acceso. Para ingresar hace falta que un administrador le asigne una
    /// contraseña o le cargue el <see cref="CorreoInstitucional"/>.
    /// </para>
    /// <para>
    /// El nombre de usuario de Identity (<see cref="IdentityUser{TKey}.UserName"/>) es siempre el
    /// <see cref="Documento"/> como texto. Los dos se cambian juntos, en el servicio de usuarios.
    /// </para>
    /// </remarks>
    public class Usuario : IdentityUser<int>
    {
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(255, ErrorMessage = "El nombre no puede superar los 255 caracteres.")]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "El apellido es obligatorio.")]
        [StringLength(255, ErrorMessage = "El apellido no puede superar los 255 caracteres.")]
        public string Apellido { get; set; } = string.Empty;

        /// <summary>
        /// Número de documento. Es único: identifica a la persona y es con lo que ingresa.
        /// </summary>
        [Range(1000000, 99999999, ErrorMessage = "El número de documento debe estar entre 1.000.000 y 99.999.999.")]
        public int Documento { get; set; }

        public TipoSexo? Sexo { get; set; }

        public DateTime? FechaNacimiento { get; set; }

        [StringLength(255, ErrorMessage = "El lugar de nacimiento no puede superar los 255 caracteres.")]
        public string? LugarNacimiento { get; set; }

        [StringLength(255, ErrorMessage = "La dirección no puede superar los 255 caracteres.")]
        public string? Direccion { get; set; }

        public TipoGrupoSanguineo? GrupoSanguineo { get; set; }

        /// <summary>
        /// Correo de la cuenta de Microsoft de la institución. Es opcional y lo carga un
        /// administrador: habilita el ingreso con Microsoft. La primera vez que la persona entra
        /// con ese correo, su identidad queda enlazada y el correo no se vuelve a usar para
        /// reconocerla.
        /// </summary>
        [StringLength(100, ErrorMessage = "El correo institucional no puede superar los 100 caracteres.")]
        [RegularExpression(@"^[^@\s]+@bomberoschivilcoy\.org\.ar$", ErrorMessage = "El correo institucional tiene que ser del dominio @bomberoschivilcoy.org.ar.")]
        public string? CorreoInstitucional { get; set; }

        /// <summary>
        /// Indica que la contraseña fue asignada por un administrador y debe cambiarse en el próximo ingreso.
        /// </summary>
        public bool DebeCambiarContrasena { get; set; }

        public Contacto? Contacto { get; set; }

        /// <summary>Foto de la persona.</summary>
        public ImagenPersonal? Imagen { get; set; }

        public List<VehiculoPersonal> VehiculosPersonales { get; set; } = new();

        /// <summary>
        /// Fichas de personal de esta persona. A lo sumo una de cada tipo.
        /// </summary>
        public List<Ficha> Fichas { get; set; } = new();

        /// <summary>Nombre y apellido, como se muestra en pantalla.</summary>
        /// <summary>
        /// Deshabilitado por un administrador: bloqueado sin vencimiento. El bloqueo por intentos
        /// fallidos, en cambio, vence solo a los pocos minutos.
        /// </summary>
        [NotMapped]
        public bool EstaDeshabilitado => LockoutEnd is DateTimeOffset fin && fin > DateTimeOffset.UtcNow.AddYears(50);

        [NotMapped]
        public string NombreParaMostrar => $"{Nombre} {Apellido}".Trim();

        /// <summary>Apellido y nombre, como se ordena en los listados.</summary>
        [NotMapped]
        public string ApellidoYNombre => string.IsNullOrWhiteSpace(Apellido) ? Nombre : $"{Apellido}, {Nombre}";

        /// <summary>Edad en años cumplidos, o <c>null</c> si no se cargó la fecha de nacimiento.</summary>
        [NotMapped]
        public int? Edad
        {
            get
            {
                if (FechaNacimiento is not DateTime nacimiento)
                    return null;

                var hoy = DateTime.Today;
                var edad = hoy.Year - nacimiento.Year;
                return nacimiento.Date > hoy.AddYears(-edad) ? edad - 1 : edad;
            }
        }
    }
}
