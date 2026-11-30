using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using FireForce.Data.Models.Imagenes;
using FireForce.Data.Models.Personas.Personal.Componentes;
using FireForce.Data.Models.Usuarios;
using FireForce.Data.Models.Vehiculos;
using FireForce.Shared.Enums;

namespace FireForce.Data.Models.Personas.Personal
{
    /// <summary>
    /// Clase abstracta que representa a una persona que es parte del personal de la institución.
    /// </summary>
    public abstract class Personal : Persona
    {
        /// <summary>
        /// Identificador (oid) de la cuenta de Microsoft Entra ID de la persona. Es opcional: lo
        /// tienen las fichas cargadas cuando el alta consultaba Microsoft, y sirve para reconocer
        /// a la persona la primera vez que ingresa con Microsoft. Las fichas nuevas no lo tienen.
        /// </summary>
        public Guid? EntraId { get; set; }

        /// <summary>
        /// Correo institucional (UPN de Microsoft). Es opcional: no todos tienen cuenta de la
        /// institución. Cuando está, tiene que ser del dominio de la institución.
        /// </summary>
        [MaxLength(50, ErrorMessage = "El correo institucional no puede superar los 50 caracteres.")]
        [RegularExpression(@"^[^@\s]+@bomberoschivilcoy\.org\.ar$", ErrorMessage = "El correo institucional tiene que ser del dominio @bomberoschivilcoy.org.ar.")]
        public string? UPN { get; set; }

        /// <summary>
        /// Grupo sanguíneo de la persona.
        /// </summary>
        public TipoGrupoSanguineo? GrupoSanguineo { get; set; }

        /// <summary>
        /// Fecha de nacimiento de la persona. Es opcional.
        /// </summary>
        public DateTime? FechaNacimiento { get; set; }

        /// <summary>
        /// Edad calculada en base a la fecha de nacimiento.
        /// </summary>
        public override int Edad
        {
            get
            {
                if (FechaNacimiento.HasValue)
                {
                    var today = DateTime.Today;
                    int edad = today.Year - FechaNacimiento.Value.Year;

                    if (FechaNacimiento.Value.Date > today.AddYears(-edad))
                        edad--;

                    return edad;
                }
                return 0;
            }
        }

        /// <summary>
        /// Lugar de nacimiento de la persona. Longitud máxima de 255 caracteres.
        /// </summary>
        [StringLength(255)]
        public string? LugarNacimiento { get; set; }

        /// <summary>
        /// Información de contacto de la persona. Es opcional.
        /// </summary>
        public Contacto? Contacto { get; set; }

        /// <summary>
        /// Relación con la entidad Imagen_Personal, que representa la imagen asociada a este objeto.
        /// </summary>
        public Imagen_Personal? Imagen { get; set; }

        /// <summary>
        /// Lista de vehículos personales asociados a la persona. Inicializada como una lista vacía por defecto.
        /// </summary>
        public List<Vehiculo_Personal> VehiculosPersonales { get; set; } = new();

        /// <summary>
        /// Fecha en la que se realizó la aceptación. Puede ser nula.
        /// </summary>
        public DateTime? FechaAceptacion { get; set; }

        /// <summary>
        /// Cuenta de usuario a la que pertenece esta ficha. Es nula mientras la persona no tenga
        /// una cuenta para ingresar al sistema.
        /// </summary>
        public int? UsuarioId { get; set; }

        /// <summary>
        /// Navegación a la cuenta de usuario dueña de esta ficha.
        /// </summary>
        public Usuario? Usuario { get; set; }
    }
}
