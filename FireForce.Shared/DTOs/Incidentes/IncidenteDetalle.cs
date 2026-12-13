using FireForce.Shared.Enums.Discriminadores;
using FireForce.Shared.Enums.Firmas;
using FireForce.Shared.Extensions;

namespace FireForce.Shared.DTOs.Incidentes
{
    /// <summary>
    /// La persona con sesión iniciada, vista desde el módulo de Incidentes.
    /// </summary>
    /// <param name="SolicitanteId">Ficha con la que reporta: la de bombero si tiene, o la que tenga.</param>
    /// <param name="EsBombero">Los que no son bomberos solo pueden reportar novedades.</param>
    public sealed record ActorDeIncidentes(int SolicitanteId, string Nombre, bool EsBombero);

    /// <summary>Un incidente, con lo que muestra la lista.</summary>
    /// <param name="EncargadoNombre">
    /// El encargado actual del móvil o de la dependencia, si el incidente no está resuelto; el
    /// que lo resolvió, si lo está.
    /// </param>
    public sealed record IncidenteParaLista(
        int Id,
        DateTime Fecha,
        string Descripcion,
        CategoriaIncidente Categoria,
        EstadoIncidente Estado,
        TipoDeIncidente Tipo,
        string ObjetoAfectado,
        string SolicitanteNombre,
        string EncargadoNombre,
        int CantidadFirmas,
        int CantidadTareas)
    {
        public string CategoriaParaMostrar => Categoria.GetDisplayName();

        public string EstadoParaMostrar => Estado.GetDisplayName();
    }

    /// <summary>
    /// Un incidente completo, para el detalle. Las acciones que se le muestran a quien lo mira
    /// (<see cref="PuedeResolver"/>, <see cref="PuedeDerivar"/> y las de cada tarea) las calcula
    /// el servicio, que es quien después las autoriza.
    /// </summary>
    public sealed record IncidenteDetalle(
        int Id,
        DateTime Fecha,
        string Descripcion,
        CategoriaIncidente Categoria,
        EstadoIncidente Estado,
        TipoDeIncidente Tipo,
        string ObjetoAfectado,
        string SolicitanteNombre,
        bool SolicitanteEsBombero,
        string EncargadoNombre,
        int CantidadFirmas,
        int CantidadTareas,
        int TareasAbiertas,
        bool PuedeResolver,
        bool PuedeDerivar,
        IReadOnlyList<TareaDeIncidente> Tareas,
        IReadOnlyList<MovimientoDeIncidente> Movimientos)
    {
        public bool EstaResuelto => Estado is EstadoIncidente.Aprobado or EstadoIncidente.Desaprobado;

        /// <summary>Solo un bombero recibe firmas, y nunca por una novedad.</summary>
        public bool PuedeRecibirFirmas => Categoria != CategoriaIncidente.Novedad && SolicitanteEsBombero;
    }

    /// <summary>Una tarea derivada, con sus subtareas.</summary>
    public sealed record TareaDeIncidente(
        int Id,
        string Nombre,
        string Descripcion,
        DateTime Fecha,
        EstadoTarea Estado,
        string DependenciaNombre,
        string EncargadoNombre,
        bool PuedeGestionar,
        IReadOnlyList<TareaDeIncidente> Subtareas)
    {
        public string EstadoParaMostrar => Estado.GetDisplayName();
    }

    /// <summary>Una entrada de la bitácora del incidente.</summary>
    public sealed record MovimientoDeIncidente(DateTime Fecha, TipoMovimiento Tipo, string Descripcion, string AutorNombre)
    {
        public string TipoParaMostrar => Tipo.GetDisplayName();
    }

    /// <summary>Códigos de los problemas de Incidentes.</summary>
    public static class CodigosDeIncidentes
    {
        public const string NoEncontrado = "incidentes.no-encontrado";
        public const string TareaNoEncontrada = "incidentes.tarea-no-encontrada";
        public const string SinFicha = "incidentes.sin-ficha";
        public const string SoloNovedades = "incidentes.solo-novedades";
        public const string MovilInexistente = "incidentes.movil-inexistente";
        public const string MovilSinEncargado = "incidentes.movil-sin-encargado";
        public const string DependenciaInexistente = "incidentes.dependencia-inexistente";
        public const string NoEsEncargado = "incidentes.no-es-encargado";
        public const string YaResuelto = "incidentes.ya-resuelto";
        public const string TareasAbiertas = "incidentes.tareas-abiertas";
        public const string NovedadSinFirmas = "incidentes.novedad-sin-firmas";
        public const string FirmasSoloBomberos = "incidentes.firmas-solo-bomberos";
        public const string TareaPadreAjena = "incidentes.tarea-padre-ajena";

        /// <summary>
        /// Otra persona resolvió, derivó o cambió el incidente mientras tanto: la pantalla tiene
        /// que volver a cargarlo.
        /// </summary>
        public const string CambioConcurrente = "incidentes.cambio-concurrente";
    }
}
