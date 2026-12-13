using System.ComponentModel.DataAnnotations;
using FireForce.Client.Data.Mappers;
using FireForce.Client.Data.ViewModels.Incidentes;
using FireForce.Client.Helpers;
using FireForce.Data;
using FireForce.Data.Models.Grupos.Dependencias;
using FireForce.Data.Models.Otros.Firmas;
using FireForce.Data.Models.Personas;
using FireForce.Data.Models.Fichas;
using FireForce.Data.Models.Vehiculos.Flota;
using FireForce.Shared.Enums.Firmas;
using FireForce.Shared.Extensions;
using FireForce.Shared.Validacion;
using Microsoft.EntityFrameworkCore;

namespace FireForce.Client.Services
{
    /// <summary>
    /// Gestiona el ciclo de vida completo de un incidente: alta, aprobación, rechazo,
    /// derivación mediante tareas y la bitácora de movimientos.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Las tareas se manejan desde acá y no desde un servicio aparte porque no tienen vida propia:
    /// existen siempre dentro de un incidente y derivar implica tocar el incidente y la tarea en la
    /// misma operación.
    /// </para>
    /// <para>
    /// A diferencia de los servicios más viejos del proyecto, este usa
    /// <see cref="IDbContextFactory{TContext}"/> y crea un contexto por operación en lugar de
    /// inyectar el <c>BomberosDbContext</c> scoped. En Blazor Server el contexto scoped se comparte
    /// entre todos los componentes del circuito, y cuando dos componentes cargan datos a la vez
    /// (por ejemplo la grilla y el modal de detalle) termina en "A second operation was started on
    /// this context instance". Con un contexto por operación ese problema desaparece. Es el patrón
    /// a replicar cuando se modernicen los demás servicios.
    /// </para>
    /// </remarks>
    public interface IIncidenteService
    {
        /// <summary>Lista los incidentes, opcionalmente filtrados por estado.</summary>
        Task<List<IncidenteBase>> ObtenerIncidentesAsync(EstadoIncidente? estado = null);

        /// <summary>Obtiene un incidente con su solicitante, encargado, tareas y bitácora.</summary>
        Task<IncidenteBase> ObtenerIncidentePorIdAsync(int incidenteId);

        /// <summary>
        /// Quién está usando el módulo, visto desde Incidentes: con qué ficha reporta y de qué es
        /// encargado. Devuelve <c>null</c> si la cuenta no tiene una ficha de personal (o si no
        /// hay sesión): esa cuenta puede mirar, pero no reportar ni resolver.
        /// </summary>
        Task<ActorDeIncidentes?> ObtenerActorAsync();

        /// <summary>
        /// Registra un incidente nuevo. Ni el solicitante ni el encargado se reciben por parámetro:
        /// el solicitante es quien tiene la sesión iniciada y el encargado sale del móvil o de la
        /// dependencia afectada.
        /// </summary>
        Task CrearIncidenteAsync(IncidenteFormViewModel datos);

        /// <summary>
        /// Aprueba el incidente y otorga al solicitante las firmas indicadas en
        /// <paramref name="datos"/>. Solo lo puede hacer el encargado del incidente.
        /// </summary>
        Task AprobarIncidenteAsync(int incidenteId, ResolucionIncidenteViewModel datos);

        /// <summary>Rechaza el incidente. No otorga firmas. Solo lo puede hacer su encargado.</summary>
        Task RechazarIncidenteAsync(int incidenteId, ResolucionIncidenteViewModel datos);

        /// <summary>
        /// Deriva el incidente a otro departamento creando una tarea. Si se indica una tarea
        /// padre, la nueva tarea queda como subtarea de esa. Deriva el encargado del incidente o,
        /// si hay tarea padre, el encargado de esa tarea.
        /// </summary>
        Task<Tarea> DerivarIncidenteAsync(int incidenteId, DerivacionViewModel datos);

        /// <summary>
        /// Cambia el estado de una tarea y lo registra en la bitácora del incidente. Solo lo puede
        /// hacer el encargado de la tarea.
        /// </summary>
        Task CambiarEstadoTareaAsync(int tareaId, CambioEstadoTareaViewModel datos);

        /// <summary>Móviles y embarcaciones de la flota que tienen encargado asignado.</summary>
        Task<List<VehiculoSalida>> ObtenerMovilesDisponiblesAsync();

        /// <summary>Dependencias que pueden recibir un incidente o una derivación.</summary>
        Task<List<Dependencia>> ObtenerDependenciasAsync();
    }

    /// <summary>
    /// La persona con sesión iniciada, vista desde el módulo de Incidentes.
    /// </summary>
    /// <param name="SolicitanteId">Ficha con la que reporta: la de bombero si tiene, o la que tenga.</param>
    /// <param name="EsBombero">Los que no son bomberos solo pueden reportar novedades.</param>
    /// <param name="Fichas">Todas las fichas de la cuenta; se usan para saber de qué es encargada.</param>
    public record ActorDeIncidentes(int SolicitanteId, string Nombre, bool EsBombero, IReadOnlySet<int> Fichas)
    {
        /// <summary>Indica si esta persona es el encargado identificado por <paramref name="encargadoId"/>.</summary>
        public bool EsEncargado(int encargadoId) => Fichas.Contains(encargadoId);
    }

    public class IncidenteService : IIncidenteService
    {
        private readonly IDbContextFactory<BomberosDbContext> _contextFactory;
        private readonly IUsuarioActual _usuarioActual;

        public IncidenteService(IDbContextFactory<BomberosDbContext> contextFactory, IUsuarioActual usuarioActual)
        {
            _contextFactory = contextFactory;
            _usuarioActual = usuarioActual;
        }

        // ---------------------------------------------------------------------
        //  Quién actúa
        // ---------------------------------------------------------------------

        public async Task<ActorDeIncidentes?> ObtenerActorAsync()
        {
            var cuenta = await _usuarioActual.ObtenerAsync();
            if (cuenta is null || cuenta.Fichas.Count == 0)
            {
                return null;
            }

            // Se reporta con la ficha de bombero si la hay: es la única que puede recibir firmas.
            var ficha = cuenta.FichaDeBombero ?? cuenta.Fichas[0];

            return new ActorDeIncidentes(
                ficha.FichaId,
                ficha.NombreCompleto,
                EsBombero: cuenta.FichaDeBombero is not null,
                cuenta.Fichas.Select(f => f.FichaId).ToHashSet());
        }

        /// <summary>
        /// Devuelve la ficha con la que el usuario actual actúa como encargado, o corta la
        /// operación si no lo es. La pantalla ya oculta las acciones a quien no corresponde, pero
        /// la autoridad es este servicio: el autor nunca llega como dato desde la pantalla.
        /// </summary>
        private async Task<int> RequerirEncargadoAsync(int encargadoId, string accion)
        {
            var actor = await ObtenerActorAsync();

            if (actor is null || !actor.EsEncargado(encargadoId))
            {
                throw new InvalidOperationException($"Solo el encargado puede {accion}.");
            }

            return encargadoId;
        }

        // ---------------------------------------------------------------------
        //  Lecturas
        // ---------------------------------------------------------------------

        public async Task<List<IncidenteBase>> ObtenerIncidentesAsync(EstadoIncidente? estado = null)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            IQueryable<IncidenteBase> consulta = context.Incidentes
                .Include(i => i.Solicitante)
                .Include(i => i.Encargado)
                .Include(i => i.Tareas)
                .AsNoTracking();

            if (estado.HasValue)
            {
                consulta = consulta.Where(i => i.Estado == estado.Value);
            }

            var incidentes = await consulta.OrderByDescending(i => i.Fecha).ToListAsync();

            // Los datos del objeto afectado dependen del subtipo, así que se cargan aparte para no
            // arrastrar Include condicionales sobre la jerarquía.
            await CargarObjetoAfectadoAsync(context, incidentes);

            return incidentes;
        }

        public async Task<IncidenteBase> ObtenerIncidentePorIdAsync(int incidenteId)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            var incidente = await context.Incidentes
                .Include(i => i.Solicitante)
                .Include(i => i.Encargado)
                .Include(i => i.Movimientos).ThenInclude(m => m.Autor)
                .Include(i => i.Tareas).ThenInclude(t => t.Dependencia)
                .Include(i => i.Tareas).ThenInclude(t => t.Encargado)
                // Movimientos y Tareas son colecciones hermanas: en una sola consulta se
                // multiplican entre sí (20 tareas x 100 movimientos = 2000 filas).
                .AsSplitQuery()
                .AsNoTracking()
                .FirstOrDefaultAsync(i => i.Id == incidenteId)
                ?? throw new KeyNotFoundException($"No se encontró el incidente con el ID {incidenteId}.");

            await CargarObjetoAfectadoAsync(context, new List<IncidenteBase> { incidente });

            return incidente;
        }

        public async Task<List<VehiculoSalida>> ObtenerMovilesDisponiblesAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            // El DbSet de VehiculoSalida ya restringe a la flota propia (móviles y embarcaciones):
            // deja afuera los vehículos afectados y los particulares de la misma tabla TPH.
            return await context.VehiculoSalidas
                .Include(v => v.Encargado)
                .Where(v => v.EncargadoId != null)
                .OrderBy(v => v.NumeroMovil)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<List<Dependencia>> ObtenerDependenciasAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            return await context.Dependencias
                .Include(d => d.Encargado)
                .OrderBy(d => d.NombreDependencia)
                .AsNoTracking()
                .ToListAsync();
        }

        // ---------------------------------------------------------------------
        //  Alta
        // ---------------------------------------------------------------------

        public async Task CrearIncidenteAsync(IncidenteFormViewModel datos)
        {
            ArgumentNullException.ThrowIfNull(datos);

            // Quién reporta no viene de la pantalla: es quien tiene la sesión iniciada.
            var actor = await ObtenerActorAsync()
                ?? throw new InvalidOperationException(
                    "Tu cuenta no tiene una ficha de personal asociada, así que no puede registrar incidentes.");

            // --- Paso A: el formulario, con las mismas Data Annotations que usa la pantalla ---
            datos.SolicitanteId = actor.SolicitanteId;
            datos.SolicitanteEsBombero = actor.EsBombero;

            ValidationHelper.Validar(datos);

            if (!Enum.IsDefined(datos.Tipo) || !Enum.IsDefined(datos.Categoria))
            {
                throw new ValidationException("El tipo o la categoría del incidente no son válidos.");
            }

            var incoherencias = datos.ObtenerErroresDeCoherencia().ToList();
            if (incoherencias.Count > 0)
            {
                throw new ValidationException(string.Join(" ", incoherencias));
            }

            var incidente = datos.ToIncidente();
            incidente.SolicitanteId = actor.SolicitanteId;

            incidente.Fecha = DateTime.Now;
            incidente.Estado = EstadoIncidente.Pendiente;
            incidente.CantidadFirmas = 0;

            ValidationHelper.Validar(incidente);

            await using var context = await _contextFactory.CreateDbContextAsync();

            // --- Paso B: validaciones caras (contra la base) ---
            var solicitante = await context.Fichas
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.FichaId == incidente.SolicitanteId)
                ?? throw new KeyNotFoundException($"No se encontró la persona con el ID {incidente.SolicitanteId}.");

            // Regla de negocio: una persona que no es bombero solo puede reportar novedades.
            if (solicitante is not Bombero && incidente.Categoria != CategoriaIncidente.Novedad)
            {
                throw new InvalidOperationException(
                    "Solo los bomberos pueden registrar incidentes de una categoría distinta de Novedad.");
            }

            // El encargado sale del móvil o de la dependencia afectada, nunca lo elige quien carga.
            incidente.EncargadoId = incidente switch
            {
                IncidenteMovil movil => await ResolverEncargadoDeMovilAsync(context, movil.VehiculoId),
                IncidenteDependencia dependencia => await ResolverEncargadoDeDependenciaAsync(context, dependencia.DependenciaId),
                _ => throw new NotSupportedException($"Tipo de incidente no soportado: {incidente.GetType().Name}.")
            };

            incidente.Movimientos.Add(new MovimientoIncidente
            {
                Tipo = TipoMovimiento.Creacion,
                AutorId = incidente.SolicitanteId,
                Descripcion = $"Se registró el incidente ({incidente.Categoria.GetDisplayName()})."
            });

            context.Incidentes.Add(incidente);
            await context.SaveChangesAsync();
        }

        // ---------------------------------------------------------------------
        //  Resolución
        // ---------------------------------------------------------------------

        public async Task AprobarIncidenteAsync(int incidenteId, ResolucionIncidenteViewModel datos)
        {
            ArgumentNullException.ThrowIfNull(datos);
            ValidationHelper.Validar(datos);

            var cantidadFirmas = datos.CantidadFirmas;
            var observaciones = datos.Observaciones;

            await using var context = await _contextFactory.CreateDbContextAsync();

            var incidente = await ObtenerParaResolverAsync(context, incidenteId);
            var autorId = await RequerirEncargadoAsync(incidente.EncargadoId, "aprobar el incidente");

            if (cantidadFirmas > 0)
            {
                // Reglas de negocio de las firmas. Se validan las dos por separado a propósito:
                // hoy una implica la otra, pero si mañana se agrega una categoría nueva que no sea
                // Novedad, la restricción de "solo bomberos" tiene que seguir valiendo igual.
                if (incidente.Categoria == CategoriaIncidente.Novedad)
                {
                    throw new InvalidOperationException("Las novedades no otorgan firmas.");
                }

                if (incidente.Solicitante is not Bombero)
                {
                    throw new InvalidOperationException("Solo se otorgan firmas a un bombero.");
                }
            }

            incidente.Estado = EstadoIncidente.Aprobado;
            incidente.CantidadFirmas = cantidadFirmas;

            var detalle = cantidadFirmas > 0
                ? $"Se aprobó el incidente y se otorgaron {cantidadFirmas} firma(s)."
                : "Se aprobó el incidente sin otorgar firmas.";

            incidente.Movimientos.Add(new MovimientoIncidente
            {
                Tipo = TipoMovimiento.CambioDeEstado,
                AutorId = autorId,
                Descripcion = Combinar(detalle, observaciones)
            });

            await context.SaveChangesAsync();
        }

        public async Task RechazarIncidenteAsync(int incidenteId, ResolucionIncidenteViewModel datos)
        {
            ArgumentNullException.ThrowIfNull(datos);
            ValidationHelper.Validar(datos);

            var observaciones = datos.Observaciones;

            await using var context = await _contextFactory.CreateDbContextAsync();

            var incidente = await ObtenerParaResolverAsync(context, incidenteId);
            var autorId = await RequerirEncargadoAsync(incidente.EncargadoId, "rechazar el incidente");

            incidente.Estado = EstadoIncidente.Desaprobado;
            incidente.CantidadFirmas = 0;

            incidente.Movimientos.Add(new MovimientoIncidente
            {
                Tipo = TipoMovimiento.CambioDeEstado,
                AutorId = autorId,
                Descripcion = Combinar("Se rechazó el incidente.", observaciones)
            });

            await context.SaveChangesAsync();
        }

        // ---------------------------------------------------------------------
        //  Derivación (tareas)
        // ---------------------------------------------------------------------

        public async Task<Tarea> DerivarIncidenteAsync(int incidenteId, DerivacionViewModel datos)
        {
            ArgumentNullException.ThrowIfNull(datos);
            ValidationHelper.Validar(datos);

            var dependenciaDestinoId = datos.DependenciaDestinoId;
            var nombre = datos.Nombre;
            var descripcion = datos.Descripcion;
            var tareaPadreId = datos.TareaPadreId;

            await using var context = await _contextFactory.CreateDbContextAsync();

            var incidente = await ObtenerParaResolverAsync(context, incidenteId);

            var dependencia = await context.Dependencias
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.DependenciaId == dependenciaDestinoId)
                ?? throw new KeyNotFoundException($"No se encontró la dependencia con el ID {dependenciaDestinoId}.");

            // Deriva quien tiene el asunto en ese momento: el encargado del incidente o, en una
            // cadena de derivaciones, el encargado de la tarea que se está derivando.
            int autorId;

            if (tareaPadreId.HasValue)
            {
                var tareaPadre = await context.Tareas
                    .AsNoTracking()
                    .FirstOrDefaultAsync(t => t.Id == tareaPadreId.Value && t.IncidenteId == incidenteId)
                    ?? throw new InvalidOperationException(
                        "La tarea padre indicada no pertenece a este incidente.");

                autorId = await RequerirEncargadoAsync(tareaPadre.EncargadoId, "derivar esta tarea");
            }
            else
            {
                autorId = await RequerirEncargadoAsync(incidente.EncargadoId, "derivar el incidente");
            }

            var tarea = new Tarea
            {
                Nombre = nombre.Trim(),
                Descripcion = descripcion.Trim(),
                Estado = EstadoTarea.Pendiente,
                IncidenteId = incidenteId,
                DependenciaId = dependencia.DependenciaId,
                EncargadoId = dependencia.EncargadoId,
                TareaPadreId = tareaPadreId
            };

            ValidationHelper.Validar(tarea);

            context.Tareas.Add(tarea);

            // Derivar significa que el incidente pasó a estar en curso en otro departamento.
            if (incidente.Estado == EstadoIncidente.Pendiente)
            {
                incidente.Estado = EstadoIncidente.EnProceso;
            }

            incidente.Movimientos.Add(new MovimientoIncidente
            {
                Tipo = TipoMovimiento.CreacionDeTarea,
                AutorId = autorId,
                Descripcion = $"Se derivó a {dependencia.NombreDependencia}: {tarea.Nombre}."
            });

            await context.SaveChangesAsync();

            return tarea;
        }

        public async Task CambiarEstadoTareaAsync(int tareaId, CambioEstadoTareaViewModel datos)
        {
            ArgumentNullException.ThrowIfNull(datos);
            ValidationHelper.Validar(datos);

            if (!Enum.IsDefined(datos.Estado))
            {
                throw new ValidationException("El estado de la tarea no es válido.");
            }

            var nuevoEstado = datos.Estado;
            var observaciones = datos.Observaciones;

            await using var context = await _contextFactory.CreateDbContextAsync();

            var tarea = await context.Tareas
                .Include(t => t.Dependencia)
                .Include(t => t.Incidente).ThenInclude(i => i.Movimientos)
                .FirstOrDefaultAsync(t => t.Id == tareaId)
                ?? throw new KeyNotFoundException($"No se encontró la tarea con el ID {tareaId}.");

            // Misma regla que aprobar/rechazar/derivar: un incidente resuelto no admite cambios.
            // La UI oculta los botones, pero el servicio es la fuente de verdad.
            if (tarea.Incidente.Estado is EstadoIncidente.Aprobado or EstadoIncidente.Desaprobado)
            {
                throw new InvalidOperationException(
                    $"El incidente ya fue resuelto ({tarea.Incidente.Estado.GetDisplayName()}) y sus tareas no admiten cambios.");
            }

            var autorId = await RequerirEncargadoAsync(tarea.EncargadoId, "cambiar el estado de esta tarea");

            if (tarea.Estado == nuevoEstado)
            {
                return;
            }

            var estadoAnterior = tarea.Estado;
            tarea.Estado = nuevoEstado;

            tarea.Incidente.Movimientos.Add(new MovimientoIncidente
            {
                Tipo = TipoMovimiento.CambioDeEstado,
                AutorId = autorId,
                Descripcion = Combinar(
                    $"La tarea \"{tarea.Nombre}\" pasó de {estadoAnterior.GetDisplayName()} a {nuevoEstado.GetDisplayName()}.",
                    observaciones)
            });

            await context.SaveChangesAsync();
        }

        // ---------------------------------------------------------------------
        //  Apoyo
        // ---------------------------------------------------------------------

        private static async Task<IncidenteBase> ObtenerParaResolverAsync(BomberosDbContext context, int incidenteId)
        {
            var incidente = await context.Incidentes
                .Include(i => i.Solicitante)
                .Include(i => i.Movimientos)
                .FirstOrDefaultAsync(i => i.Id == incidenteId)
                ?? throw new KeyNotFoundException($"No se encontró el incidente con el ID {incidenteId}.");

            if (incidente.Estado is EstadoIncidente.Aprobado or EstadoIncidente.Desaprobado)
            {
                throw new InvalidOperationException(
                    $"El incidente ya fue resuelto ({incidente.Estado.GetDisplayName()}) y no admite cambios.");
            }

            return incidente;
        }

        private static async Task<int> ResolverEncargadoDeMovilAsync(BomberosDbContext context, int vehiculoId)
        {
            // Consultar por el DbSet de VehiculoSalida garantiza que sea un móvil o una embarcación
            // de la flota: los vehículos afectados y los particulares comparten tabla pero no subtipo.
            var vehiculo = await context.VehiculoSalidas
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.VehiculoId == vehiculoId)
                ?? throw new KeyNotFoundException(
                    $"No se encontró un móvil o embarcación de la flota con el ID {vehiculoId}.");

            if (vehiculo.EncargadoId is null)
            {
                throw new InvalidOperationException(
                    $"El móvil {vehiculo.NumeroMovil} no tiene un encargado asignado, " +
                    "así que no se le pueden registrar incidentes. Asignale un encargado primero.");
            }

            return vehiculo.EncargadoId.Value;
        }

        private static async Task<int> ResolverEncargadoDeDependenciaAsync(BomberosDbContext context, int dependenciaId)
        {
            var dependencia = await context.Dependencias
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.DependenciaId == dependenciaId)
                ?? throw new KeyNotFoundException($"No se encontró la dependencia con el ID {dependenciaId}.");

            return dependencia.EncargadoId;
        }

        /// <summary>
        /// Carga el móvil o la dependencia de cada incidente según su subtipo.
        /// </summary>
        private static async Task CargarObjetoAfectadoAsync(BomberosDbContext context, List<IncidenteBase> incidentes)
        {
            var moviles = incidentes.OfType<IncidenteMovil>().ToList();
            if (moviles.Count > 0)
            {
                var ids = moviles.Select(i => i.VehiculoId).Distinct().ToList();
                var vehiculos = await context.VehiculoSalidas
                    .Where(v => ids.Contains(v.VehiculoId))
                    .AsNoTracking()
                    .ToDictionaryAsync(v => v.VehiculoId);

                foreach (var incidente in moviles)
                {
                    if (vehiculos.TryGetValue(incidente.VehiculoId, out var vehiculo))
                    {
                        incidente.Vehiculo = vehiculo;
                    }
                }
            }

            var dependencias = incidentes.OfType<IncidenteDependencia>().ToList();
            if (dependencias.Count > 0)
            {
                var ids = dependencias.Select(i => i.DependenciaId).Distinct().ToList();
                var registros = await context.Dependencias
                    .Where(d => ids.Contains(d.DependenciaId))
                    .AsNoTracking()
                    .ToDictionaryAsync(d => d.DependenciaId);

                foreach (var incidente in dependencias)
                {
                    if (registros.TryGetValue(incidente.DependenciaId, out var dependencia))
                    {
                        incidente.Dependencia = dependencia;
                    }
                }
            }
        }

        private static string Combinar(string detalle, string? observaciones) =>
            string.IsNullOrWhiteSpace(observaciones) ? detalle : $"{detalle} {observaciones.Trim()}";
    }
}
