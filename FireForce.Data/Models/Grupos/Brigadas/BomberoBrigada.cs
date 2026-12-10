using System.ComponentModel.DataAnnotations.Schema;
using FireForce.Data.Models.Fichas;

namespace FireForce.Data.Models.Grupos.Brigadas
{
    public class BomberoBrigada
    {
        public int? BomberoId { get; set; }
        [ForeignKey(nameof(BomberoId))]
        public Bombero? Bombero { get; set; }

        public int? BrigadaId { get; set; }
        [ForeignKey(nameof(BrigadaId))]
        public Brigada? Brigada { get; set; }
    }
}
