using FireForce.Shared.DTOs.Socios;
using FireForce.Shared.Enums.Socios;
using FireForce.Shared.Resultados;

namespace FireForce.Shared.Services
{
    /// <summary>
    /// Socios: alta, edición y consulta, su historial de cuota y de estado, el saldo de Cobranza y
    /// los listados impresos. El número de socio no se repite, y el documento o CUIT tampoco.
    /// </summary>
    public interface ISocioService
    {
        /// <summary>
        /// Los socios en el estado pedido, ordenados por número. Con <paramref name="texto"/>, solo los
        /// que lo tienen en el nombre y apellido, el documento o CUIT o el número.
        /// </summary>
        Task<IReadOnlyList<SocioParaLista>> BuscarAsync(TipoEstadoSocio estado, string? texto);

        /// <summary>Todos los socios, ordenados por número, para elegir uno en un <c>Select</c>.</summary>
        Task<IReadOnlyList<SocioParaSelector>> ObtenerParaSelectorAsync();

        /// <summary>Todos los datos de un socio, o el problema <c>socios.no-encontrado</c>.</summary>
        Task<Resultado<SocioDetalle>> ObtenerDetalleAsync(int id);

        /// <summary>Los datos de un socio, listos para el formulario de edición.</summary>
        Task<Resultado<DatosDeSocio>> ObtenerParaEditarAsync(int id);

        /// <summary>El número que le corresponde al próximo socio: el más alto más uno.</summary>
        Task<int> ObtenerProximoNumeroAsync();

        /// <summary>
        /// Da de alta un socio, con el primer movimiento de su cuota y de su estado, y devuelve su
        /// id. Si el número ya está tomado usa el próximo libre y lo avisa con la advertencia
        /// <c>socios.numero-reasignado</c>. Falla si el documento o CUIT ya es de otro socio.
        /// </summary>
        Task<Resultado<int>> AgregarAsync(DatosDeSocio datos);

        /// <summary>
        /// Guarda los cambios de un socio. Si cambió la cuota (monto, frecuencia o forma de pago) o
        /// el estado, cierra el movimiento vigente de ese tipo y abre uno nuevo. Falla si el número o
        /// el documento o CUIT ya son de otro socio.
        /// </summary>
        Task<Resultado> EditarAsync(int id, DatosDeSocio datos);

        /// <summary>
        /// Pasa un socio a otro estado (activarlo o darlo de baja desde la lista), con su movimiento
        /// en el historial. Si ya está en ese estado, no cambia nada.
        /// </summary>
        Task<Resultado> CambiarEstadoAsync(int id, TipoEstadoSocio estado);

        /// <summary>
        /// Los socios que pagan en efectivo, con su saldo, ordenados de mayor deuda a mayor saldo a
        /// favor y por nombre.
        /// </summary>
        Task<IReadOnlyList<SocioParaCobranza>> ObtenerParaCobranzaAsync();

        /// <summary>
        /// Los socios de la lista impresa, ordenados por número: de una zona o de todas, con o sin
        /// los inactivos.
        /// </summary>
        Task<IReadOnlyList<SocioParaImprimir>> ObtenerParaListaImpresaAsync(Zona? zona, bool incluirInactivos);

        /// <summary>
        /// Los socios de una zona para la lista de cobranza anual, ordenados por número, sin
        /// importar su estado. Sin zona, ninguno.
        /// </summary>
        Task<IReadOnlyList<SocioParaImprimir>> ObtenerParaCobranzaAnualAsync(Zona zona);

        /// <summary>
        /// Los socios de una zona a los que se les emite bono en el mes pedido según su frecuencia de
        /// pago, sin los inactivos, ordenados por número. Sin zona o con un mes inválido, ninguno.
        /// </summary>
        Task<IReadOnlyList<SocioParaImprimir>> ObtenerParaBonosAsync(Zona zona, int mes);
    }
}
