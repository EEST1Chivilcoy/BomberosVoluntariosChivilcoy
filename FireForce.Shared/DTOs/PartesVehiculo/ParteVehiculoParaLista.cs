using FireForce.Shared.Enums.Discriminadores;
using FireForce.Shared.Extensions;

namespace FireForce.Shared.DTOs.PartesVehiculo
{
    /// <summary>Una parte de vehículo, con lo que muestra la lista.</summary>
    public sealed record ParteVehiculoParaLista(int Id, string Nombre, CategoriaParteVehiculo Categoria)
    {
        /// <summary>La categoría con su nombre en español.</summary>
        public string CategoriaParaMostrar => Categoria.GetDisplayName();
    }
}
