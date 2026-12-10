using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using FireForce.Shared.Enums;

namespace FireForce.Data.Models.Fichas.Componentes
{
    public class AscensoBombero
    {
        public int AscensoBomberoId { get; set; }

        public DateOnly FechaAscenso { get; set; }


        [StringLength(255)]
        public string? Descripcion { get; set; }

        public int NumeroLibero { get; set; }

        public int NumeroActa { get; set; }

        public EscalafonJerarquico GradoAntiguo { get; set; }

        public EscalafonJerarquico GradoAscenso { get; set; }

        public int BomberoId { get; set; }
        [ForeignKey("BomberoId")]
        public Bombero PersonalAfectado { get; set; } = null!;
    }
}
