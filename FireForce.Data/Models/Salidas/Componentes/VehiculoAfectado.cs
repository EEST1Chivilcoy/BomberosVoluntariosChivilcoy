using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using FireForce.Data.Models.Vehiculos;

namespace FireForce.Data.Models.Salidas.Componentes
{
    public class VehiculoAfectado  : Vehiculo
    {
        /// <summary>
        /// Salida en la que se registró el vehículo. Es nulable porque la columna la comparten
        /// todos los vehículos (una sola tabla), pero un vehículo afectado siempre tiene su salida.
        /// </summary>
        public int? SalidaId { get; set; }

        public Planillas.Salida? Salida { get; set; }

        /// <summary>
        /// Seguro del vehículo, si se conoce. Es el seguro el que apunta al vehículo.
        /// </summary>
        public SeguroVehiculo? Seguro { get; set; }

        /// <summary>
        /// Nombre y apellido del dueño del vehículo, con un máximo de 255 caracteres.
        /// </summary>
        [StringLength(255)]
        public string? NombreYApellidoDuenio { get; set; }

        /// <summary>
        /// Color del vehículo, con un máximo de 255 caracteres.
        /// </summary>
        [StringLength(255)]
        public string? Color { get; set; }

        /// <summary>
        /// Airbag del vehículo. Indica si saltaron los airbags en caso de accidente. 
        /// </summary>
        public bool Airbag { get; set; }

        /// <summary>
        /// Observaciones adicionales sobre el vehículo.
        /// </summary>
        public string? Observaciones { get; set; }

        /// <summary>
        /// Indica si se sabe quién era el conductor del vehículo.
        /// </summary>
        public bool SeConoceConductor { get; set; } = false;

        /// <summary>
        /// Todos los ocupantes del vehículo (conductor y pasajeros).
        /// </summary>
        public List<OcupanteVehiculo> Ocupantes { get; set; } = new();
    }
}
