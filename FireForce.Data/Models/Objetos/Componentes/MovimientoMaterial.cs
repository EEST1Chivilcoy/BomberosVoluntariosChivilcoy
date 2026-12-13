using FireForce.Data.Models.Fichas;
using FireForce.Data.Models.Vehiculos.Flota;
using FireForce.Shared.Enums;

namespace FireForce.Data.Models.Objetos.Componentes
{
    public class MovimientoMaterial
    {
        public int MovimientoMaterialId { get; set; }
        public DateTime FechaIngreso { get; set; }
        public string? Observaciones { get; set; }
        public TipoMovimiento TipoMovimiento { get; set; }
        public Bombero? DestinoBombero { get; set; }
        public Movil? DestinoMovil { get; set; }
        public int Cantidad { get; set; }
        public int? MaterialId { get; set; }
        public Material? Material { get; set; }
        public bool EsComisionDirectiva { get; set; } = false;
    }
}
