using FireForce.Data.Models.Usuarios;
using FireForce.Shared.Enums.Discriminadores;

namespace FireForce.Data.Models.Fichas
{
    /// <summary>
    /// Ficha de una persona como parte del personal de la institución: bombero, cobrador o
    /// miembro de la comisión directiva.
    /// </summary>
    /// <remarks>
    /// La ficha guarda solo lo propio de ese rol. Los datos de la persona (nombre, documento,
    /// contacto, foto) están en su <see cref="Usuario"/>, una sola vez aunque tenga varias fichas.
    /// La navegación a <see cref="Usuario"/> se carga siempre junto con la ficha (AutoInclude en
    /// <c>BomberosDbContext</c>), así que <c>ficha.Usuario.Nombre</c> sirve tanto en una consulta
    /// como en memoria.
    /// </remarks>
    public abstract class Ficha
    {
        /// <summary>Identificador de la ficha.</summary>
        public int FichaId { get; set; }

        /// <summary>Tipo de ficha. Discriminador de la jerarquía.</summary>
        public TipoFicha Tipo { get; set; }

        /// <summary>Persona a la que pertenece la ficha.</summary>
        public int UsuarioId { get; set; }

        /// <inheritdoc cref="UsuarioId"/>
        public Usuario Usuario { get; set; } = null!;

        /// <summary>
        /// Fecha en que la persona fue aceptada en este rol. Es de la ficha y no de la persona:
        /// alguien puede haber ingresado como bombero un año y a la comisión otro.
        /// </summary>
        public DateTime? FechaAceptacion { get; set; }
    }
}
