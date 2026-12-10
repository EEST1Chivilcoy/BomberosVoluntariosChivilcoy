using FireForce.Data.Models.Usuarios;

namespace FireForce.Data.Models.Vehiculos
{
    /// <summary>
    /// Vehículo particular de una persona. Es del usuario, no de una de sus fichas.
    /// </summary>
    public class VehiculoPersonal : Vehiculo
    {
        public int UsuarioId { get; set; }

        public Usuario Usuario { get; set; } = null!;
    }
}
