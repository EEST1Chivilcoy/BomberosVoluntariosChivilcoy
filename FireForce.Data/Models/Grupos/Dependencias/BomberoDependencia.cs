using System.ComponentModel.DataAnnotations.Schema;
using FireForce.Data.Models.Fichas;

namespace FireForce.Data.Models.Grupos.Dependencias
{
    public class BomberoDependencia
    {
        public int? BomberoId { get; set; }
        [ForeignKey(nameof(BomberoId))]
        public Bombero? Bombero { get; set; }

        public int? DependenciaId { get; set; }
        [ForeignKey(nameof(DependenciaId))]
        public Dependencia? Dependencia { get; set; }
    }
}
