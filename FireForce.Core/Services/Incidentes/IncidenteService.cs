using FireForce.Client.Services;
using FireForce.Data;
using FireForce.Data.Models.Otros.Firmas;
using FireForce.Shared.DTOs.Incidentes;
using FireForce.Shared.DTOs.Selectores;
using FireForce.Shared.Enums.Discriminadores;
using FireForce.Shared.Enums.Firmas;
using FireForce.Shared.Extensions;
using FireForce.Shared.Resultados;
using FireForce.Shared.Services;
using FireForce.Shared.Validacion;
using Microsoft.EntityFrameworkCore;

namespace FireForce.Core.Services.Incidentes
{
    /// <inheritdoc cref="IIncidenteService"/>
    public class IncidenteService : IIncidenteService
    {
        private readonly IDbContextFactory<BomberosDbContext> _fabrica;
        private readonly IUsuarioActual _usuarioActual;

        public IncidenteService(IDbContextFactory<BomberosDbContext> fabrica, IUsuarioActual usuarioActual)
        {
            _fabrica = fabrica;
            _usuarioActual = usuarioActual;
        }

        /// <summary>Quién actúa: la ficha con la que reporta y todas las de su cuenta, para saber de qué es encargado.</summary>
        private sealed record Actuante(int SolicitanteId, string Nombre, bool EsBombero, IReadOnlySet<int> Fichas);

        // ---------------------------------------------------------------------
        //  Quién actúa
        // ---------------------------------------------------------------------

        public async Task<ActorDeIncidentes?> ObtenerActorAsync()
        {
            var actuante = await ObtenerActuanteAsync();
            return actuante is null ? null : new ActorDeIncidentes(actuante.SolicitanteId, actuante.Nombre, actuante.EsBombero);
        }

        private async Task<Actuante?> ObtenerActuanteAsync()
        {
            var cuenta = await _usuarioActual.ObtenerAsync();
            if (cuenta is null || cuenta.Fichas.Count == 0)
                return null;

            // Se reporta con la ficha de bombero si la hay: es la única que puede recibir firmas.
            var ficha = cuenta.FichaDeBombero ?? cuenta.Fichas[0];
            return new Actuante(
                ficha.FichaId,
                ficha.NombreCompleto,
                EsBombero: cuenta.FichaDeBombero is not null,
                cuenta.Fichas.Select(f => f.FichaId).ToHashSet());
        }

        // ---------------------------------------------------------------------
        //  Lecturas
        // ---------------------------------------------------------------------

        public async Task<IReadOnlyList<IncidenteParaLista>> ObtenerTodosAsync()
        {
            await using var context = await _fabrica.CreateDbContextAsync();

            var filas = await ConsultarCabeceras(context.Incidentes.AsNoTracking())
                .OrderByDescending(i => i.Fecha)
                .ThenByDescending(i => i.Id)
                .ToListAsync();

            var nombres = await NombresDeFichasAsync(context, filas.Select(f => f.EncargadoVigente));

            return filas
                .Select(f => new IncidenteParaLista(
                    f.Id, f.Fecha, f.Descripcion, f.Categoria, f.Estado, f.Tipo,
                    f.ObjetoAfectado,
                    Formatear(f.SolicitanteApellido, f.SolicitanteNombre),
                    Nombre(nombres, f.EncargadoVigente),
                    f.CantidadFirmas, f.CantidadTareas))
                .ToList();
        }

        public async Task<Resultado<IncidenteDetalle>> ObtenerDetalleAsync(int incidenteId)
        {
            await using var context = await _fabrica.CreateDbContextAsync();

            var cabecera = await ConsultarCabeceras(context.Incidentes.AsNoTracking().Where(i => i.Id == incidenteId))
                .FirstOrDefaultAsync();
            if (cabecera is null)
                return NoEncontrado();

            var tareas = await context.Tareas
                .AsNoTracking()
                .Where(t => t.IncidenteId == incidenteId)
                .OrderBy(t => t.Fecha)
                .ThenBy(t => t.Id)
                .Select(t => new FilaDeTarea(
                    t.Id, t.Nombre, t.Descripcion, t.Fecha, t.Estado, t.TareaPadreId,
                    t.Dependencia.NombreDependencia, t.EncargadoId, t.Dependencia.EncargadoId))
                .ToListAsync();

            var movimientos = await context.MovimientosIncidente
                .AsNoTracking()
                .Where(m => m.IncidenteId == incidenteId)
                .OrderByDescending(m => m.Fecha)
                .ThenByDescending(m => m.Id)
                .Select(m => new { m.Fecha, m.Tipo, m.Descripcion, m.AutorId })
                .ToListAsync();

            var resuelto = EstaResuelto(cabecera.Estado);

            // Una tarea abierta de un incidente sin resolver está a nombre del encargado actual de
            // su dependencia; una cerrada, a nombre de quien la cerró. La gestiona, abierta o
            // cerrada, el encargado actual de la dependencia.
            int EncargadoMostrado(FilaDeTarea t) =>
                !resuelto && EstaAbierta(t.Estado) ? t.EncargadoDeLaDependencia : t.EncargadoGuardado;

            var nombres = await NombresDeFichasAsync(context,
                tareas.Select(EncargadoMostrado)
                    .Concat(movimientos.Select(m => m.AutorId))
                    .Append(cabecera.EncargadoVigente));

            var actuante = await ObtenerActuanteAsync();
            bool EsDelActuante(int fichaId) => actuante?.Fichas.Contains(fichaId) == true;

            var abiertas = tareas.Count(t => EstaAbierta(t.Estado));
            var esEncargado = !resuelto && EsDelActuante(cabecera.EncargadoVigente);

            TareaDeIncidente ATarea(FilaDeTarea t, IReadOnlyList<TareaDeIncidente> subtareas) => new(
                t.Id, t.Nombre, t.Descripcion, t.Fecha, t.Estado, t.DependenciaNombre,
                Nombre(nombres, EncargadoMostrado(t)),
                PuedeGestionar: !resuelto && EsDelActuante(t.EncargadoDeLaDependencia),
                subtareas);

            // Árbol de derivaciones. Una tarea cuyo padre no está, o que quedó en un ciclo por un
            // dato corrupto, va como raíz: ninguna tarea desaparece de la vista.
            var porPadre = tareas.ToLookup(t => t.TareaPadreId);
            var visitadas = new HashSet<int>();
            IReadOnlyList<TareaDeIncidente> Ramas(IEnumerable<FilaDeTarea> filas) => filas
                .Where(t => visitadas.Add(t.Id))
                .ToList()
                .Select(t => ATarea(t, Ramas(porPadre[t.Id])))
                .ToList();

            var arbol = Ramas(tareas.Where(t => t.TareaPadreId is null || tareas.All(p => p.Id != t.TareaPadreId))).ToList();
            foreach (var huerfana in tareas.Where(t => !visitadas.Contains(t.Id)).ToList())
                arbol.AddRange(Ramas(new[] { huerfana }));

            return Resultado.ConValor(new IncidenteDetalle(
                cabecera.Id, cabecera.Fecha, cabecera.Descripcion, cabecera.Categoria, cabecera.Estado, cabecera.Tipo,
                cabecera.ObjetoAfectado,
                Formatear(cabecera.SolicitanteApellido, cabecera.SolicitanteNombre),
                cabecera.SolicitanteEsBombero,
                Nombre(nombres, cabecera.EncargadoVigente),
                cabecera.CantidadFirmas,
                tareas.Count,
                abiertas,
                PuedeResolver: esEncargado && abiertas == 0,
                PuedeDerivar: esEncargado,
                arbol,
                movimientos
                    .Select(m => new MovimientoDeIncidente(m.Fecha, m.Tipo, m.Descripcion ?? string.Empty, Nombre(nombres, m.AutorId)))
                    .ToList()));
        }

        public async Task<IReadOnlyList<MovilParaSelector>> ObtenerMovilesConEncargadoAsync()
        {
            await using var context = await _fabrica.CreateDbContextAsync();

            // El DbSet de VehiculoSalida ya restringe a la flota propia (móviles y embarcaciones).
            return await context.VehiculoSalidas
                .AsNoTracking()
                .Where(v => v.EncargadoId != null)
                .OrderBy(v => v.NumeroMovil)
                .Select(v => new MovilParaSelector(v.VehiculoId, v.NumeroMovil ?? string.Empty, v.Discriminador, v.Estado))
                .ToListAsync();
        }

        // ---------------------------------------------------------------------
        //  Alta
        // ---------------------------------------------------------------------

        public async Task<Resultado<int>> RegistrarAsync(DatosDeIncidente datos)
        {
            ArgumentNullException.ThrowIfNull(datos);

            var actuante = await ObtenerActuanteAsync();
            if (actuante is null)
                return Problema.SinPermiso(CodigosDeIncidentes.SinFicha,
                    "Tu cuenta no tiene una ficha de personal asociada, así que no puede registrar incidentes.");

            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            if (!actuante.EsBombero && datos.Categoria != CategoriaIncidente.Novedad)
                return Problema.ReglaDeNegocio(CodigosDeIncidentes.SoloNovedades,
                    "Quien no es bombero solo puede registrar novedades.", nameof(DatosDeIncidente.Categoria));

            await using var context = await _fabrica.CreateDbContextAsync();

            IncidenteBase incidente;
            if (datos.Tipo == TipoDeIncidente.Movil)
            {
                var vehiculo = await context.VehiculoSalidas
                    .AsNoTracking()
                    .Where(v => v.VehiculoId == datos.VehiculoId)
                    .Select(v => new { v.VehiculoId, v.NumeroMovil, v.EncargadoId })
                    .FirstOrDefaultAsync();
                if (vehiculo is null)
                    return Problema.ReglaDeNegocio(CodigosDeIncidentes.MovilInexistente,
                        "El móvil elegido ya no existe.", nameof(DatosDeIncidente.VehiculoId));
                if (vehiculo.EncargadoId is null)
                    return Problema.ReglaDeNegocio(CodigosDeIncidentes.MovilSinEncargado,
                        $"El móvil {vehiculo.NumeroMovil} no tiene un encargado asignado, así que no se le pueden registrar incidentes. Asignale un encargado primero.",
                        nameof(DatosDeIncidente.VehiculoId));

                incidente = new IncidenteMovil { VehiculoId = vehiculo.VehiculoId, EncargadoId = vehiculo.EncargadoId.Value };
            }
            else
            {
                var dependencia = await context.Dependencias
                    .AsNoTracking()
                    .Where(d => d.DependenciaId == datos.DependenciaId)
                    .Select(d => new { d.DependenciaId, d.EncargadoId })
                    .FirstOrDefaultAsync();
                if (dependencia is null)
                    return Problema.ReglaDeNegocio(CodigosDeIncidentes.DependenciaInexistente,
                        "La dependencia elegida ya no existe.", nameof(DatosDeIncidente.DependenciaId));

                incidente = new IncidenteDependencia { DependenciaId = dependencia.DependenciaId, EncargadoId = dependencia.EncargadoId };
            }

            incidente.Descripcion = datos.Descripcion!.Trim();
            incidente.Categoria = datos.Categoria;
            incidente.SolicitanteId = actuante.SolicitanteId;
            incidente.Fecha = DateTime.Now;
            incidente.Estado = EstadoIncidente.Pendiente;
            incidente.CantidadFirmas = 0;
            incidente.Movimientos.Add(new MovimientoIncidente
            {
                Tipo = TipoMovimiento.Creacion,
                AutorId = actuante.SolicitanteId,
                Descripcion = $"Se registró el incidente ({incidente.Categoria.GetDisplayName()})."
            });

            context.Incidentes.Add(incidente);
            await context.SaveChangesAsync();

            return Resultado.ConValor(incidente.Id);
        }

        // ---------------------------------------------------------------------
        //  Resolución
        // ---------------------------------------------------------------------

        public Task<Resultado> AprobarAsync(int incidenteId, DatosDeResolucion datos) =>
            ResolverAsync(incidenteId, datos, aprobar: true);

        public Task<Resultado> RechazarAsync(int incidenteId, DatosDeResolucion datos) =>
            ResolverAsync(incidenteId, datos, aprobar: false);

        private async Task<Resultado> ResolverAsync(int incidenteId, DatosDeResolucion datos, bool aprobar)
        {
            ArgumentNullException.ThrowIfNull(datos);

            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            await using var context = await _fabrica.CreateDbContextAsync();
            // Quién actúa se averigua antes de bloquear: esa consulta usa otra conexión, y la fila del
            // incidente no tiene que quedar bloqueada mientras tanto.
            var actuante = await ObtenerActuanteAsync();
            await using var transaccion = await context.Database.BeginTransactionAsync();

            // Con la fila del incidente bloqueada, nadie lo resuelve, lo deriva ni le cambia una
            // tarea hasta que esta operación termine: lo que se comprueba abajo no cambia antes de
            // guardar.
            var estado = await BloquearIncidenteAsync(context, incidenteId);
            if (estado is null)
                return NoEncontrado();
            if (EstaResuelto(estado.Value))
                return YaResuelto(estado.Value);

            var incidente = await ConsultarCabeceras(context.Incidentes.AsNoTracking().Where(i => i.Id == incidenteId))
                .Select(c => new { c.EncargadoVigente, c.Categoria, c.SolicitanteEsBombero })
                .FirstAsync();

            var encargadoId = incidente.EncargadoVigente;
            if (ExigirEncargado(actuante, encargadoId, aprobar ? "aprobar el incidente" : "rechazar el incidente") is { } sinPermiso)
                return sinPermiso;

            var abiertas = await context.Tareas.CountAsync(t => t.IncidenteId == incidenteId
                && (t.Estado == EstadoTarea.Pendiente || t.Estado == EstadoTarea.EnProceso));
            if (abiertas > 0)
                return TareasAbiertas(abiertas);

            var firmas = aprobar ? datos.CantidadFirmas : 0;
            if (firmas > 0)
            {
                // Se validan las dos por separado a propósito: hoy una implica la otra, pero una
                // categoría nueva que no sea Novedad no tiene que habilitar firmas a quien no es bombero.
                if (incidente.Categoria == CategoriaIncidente.Novedad)
                    return Problema.ReglaDeNegocio(CodigosDeIncidentes.NovedadSinFirmas,
                        "Las novedades no otorgan firmas.", nameof(DatosDeResolucion.CantidadFirmas));
                if (!incidente.SolicitanteEsBombero)
                    return Problema.ReglaDeNegocio(CodigosDeIncidentes.FirmasSoloBomberos,
                        "Solo se otorgan firmas a un bombero.", nameof(DatosDeResolucion.CantidadFirmas));
            }

            // El incidente queda registrado con el encargado que lo resolvió.
            var estadoNuevo = aprobar ? EstadoIncidente.Aprobado : EstadoIncidente.Desaprobado;
            await context.Incidentes
                .Where(i => i.Id == incidenteId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(i => i.Estado, estadoNuevo)
                    .SetProperty(i => i.CantidadFirmas, firmas)
                    .SetProperty(i => i.EncargadoId, encargadoId));

            var detalle = !aprobar ? "Se rechazó el incidente."
                : firmas > 0 ? $"Se aprobó el incidente y se otorgaron {firmas} firma(s)."
                : "Se aprobó el incidente sin otorgar firmas.";
            context.MovimientosIncidente.Add(new MovimientoIncidente
            {
                IncidenteId = incidenteId,
                Tipo = TipoMovimiento.CambioDeEstado,
                AutorId = encargadoId,
                Descripcion = Combinar(detalle, datos.Observaciones)
            });
            await context.SaveChangesAsync();
            await transaccion.CommitAsync();

            return Resultado.Ok();
        }

        // ---------------------------------------------------------------------
        //  Derivación (tareas)
        // ---------------------------------------------------------------------

        public async Task<Resultado<int>> DerivarAsync(int incidenteId, DatosDeDerivacion datos)
        {
            ArgumentNullException.ThrowIfNull(datos);

            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            await using var context = await _fabrica.CreateDbContextAsync();
            // Quién actúa se averigua antes de bloquear: esa consulta usa otra conexión, y la fila del
            // incidente no tiene que quedar bloqueada mientras tanto.
            var actuante = await ObtenerActuanteAsync();
            await using var transaccion = await context.Database.BeginTransactionAsync();

            var estado = await BloquearIncidenteAsync(context, incidenteId);
            if (estado is null)
                return NoEncontrado();
            if (EstaResuelto(estado.Value))
                return YaResuelto(estado.Value);

            var destino = await context.Dependencias
                .AsNoTracking()
                .Where(d => d.DependenciaId == datos.DependenciaDestinoId)
                .Select(d => new { d.DependenciaId, d.NombreDependencia, d.EncargadoId })
                .FirstOrDefaultAsync();
            if (destino is null)
                return Problema.ReglaDeNegocio(CodigosDeIncidentes.DependenciaInexistente,
                    "La dependencia elegida ya no existe.", nameof(DatosDeDerivacion.DependenciaDestinoId));

            // Deriva quien tiene el asunto: el encargado del incidente o, en una cadena de
            // derivaciones, el encargado actual de la dependencia que tiene la tarea.
            int autorId;
            var derivaElIncidente = datos.TareaPadreId is null;
            if (datos.TareaPadreId is int tareaPadreId)
            {
                var encargadoDeLaTarea = await context.Tareas
                    .Where(t => t.Id == tareaPadreId && t.IncidenteId == incidenteId)
                    .Select(t => (int?)t.Dependencia.EncargadoId)
                    .FirstOrDefaultAsync();
                if (encargadoDeLaTarea is null)
                    return Problema.ReglaDeNegocio(CodigosDeIncidentes.TareaPadreAjena,
                        "La tarea que se quiere derivar no pertenece a este incidente.");

                autorId = encargadoDeLaTarea.Value;
                if (ExigirEncargado(actuante, autorId, "derivar esta tarea") is { } sinPermiso)
                    return sinPermiso;
            }
            else
            {
                autorId = await ConsultarCabeceras(context.Incidentes.AsNoTracking().Where(i => i.Id == incidenteId))
                    .Select(c => c.EncargadoVigente)
                    .FirstAsync();
                if (ExigirEncargado(actuante, autorId, "derivar el incidente") is { } sinPermiso)
                    return sinPermiso;
            }

            // Derivar pasa el incidente a "en proceso". Si deriva el encargado del incidente, el
            // incidente queda a su nombre: es el último que lo gestionó.
            if (derivaElIncidente)
            {
                await context.Incidentes
                    .Where(i => i.Id == incidenteId)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(i => i.Estado, EstadoIncidente.EnProceso)
                        .SetProperty(i => i.EncargadoId, autorId));
            }
            else if (estado == EstadoIncidente.Pendiente)
            {
                await context.Incidentes
                    .Where(i => i.Id == incidenteId)
                    .ExecuteUpdateAsync(s => s.SetProperty(i => i.Estado, EstadoIncidente.EnProceso));
            }

            var tarea = new Tarea
            {
                Nombre = datos.Nombre!.Trim(),
                Descripcion = datos.Descripcion!.Trim(),
                Estado = EstadoTarea.Pendiente,
                IncidenteId = incidenteId,
                DependenciaId = destino.DependenciaId,
                EncargadoId = destino.EncargadoId,
                TareaPadreId = datos.TareaPadreId
            };
            context.Tareas.Add(tarea);
            context.MovimientosIncidente.Add(new MovimientoIncidente
            {
                IncidenteId = incidenteId,
                Tipo = TipoMovimiento.CreacionDeTarea,
                AutorId = autorId,
                Descripcion = $"Se derivó a {destino.NombreDependencia}: {tarea.Nombre}."
            });
            await context.SaveChangesAsync();
            await transaccion.CommitAsync();

            return Resultado.ConValor(tarea.Id);
        }

        public async Task<Resultado> CambiarEstadoDeTareaAsync(int tareaId, DatosDeCambioDeEstado datos)
        {
            ArgumentNullException.ThrowIfNull(datos);

            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            await using var context = await _fabrica.CreateDbContextAsync();

            var incidenteId = await context.Tareas
                .Where(t => t.Id == tareaId)
                .Select(t => (int?)t.IncidenteId)
                .FirstOrDefaultAsync();
            if (incidenteId is null)
                return TareaNoEncontrada();

            // Quién actúa se averigua antes de bloquear: esa consulta usa otra conexión, y la fila del
            // incidente no tiene que quedar bloqueada mientras tanto.
            var actuante = await ObtenerActuanteAsync();
            await using var transaccion = await context.Database.BeginTransactionAsync();

            // Primero el incidente y después la tarea, en el mismo orden que aprobar y derivar.
            var estadoDelIncidente = await BloquearIncidenteAsync(context, incidenteId.Value);
            if (estadoDelIncidente is null)
                return TareaNoEncontrada();
            if (EstaResuelto(estadoDelIncidente.Value))
                return YaResuelto(estadoDelIncidente.Value);

            var tarea = await context.Tareas
                .AsNoTracking()
                .Where(t => t.Id == tareaId)
                .Select(t => new { t.Nombre, t.Estado, EncargadoActual = t.Dependencia.EncargadoId })
                .FirstOrDefaultAsync();
            if (tarea is null)
                return TareaNoEncontrada();

            if (ExigirEncargado(actuante, tarea.EncargadoActual, "cambiar el estado de esta tarea") is { } sinPermiso)
                return sinPermiso;

            if (tarea.Estado == datos.Estado)
                return Resultado.Ok();

            // La tarea queda a nombre del encargado que la gestionó.
            await context.Tareas
                .Where(t => t.Id == tareaId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(t => t.Estado, datos.Estado)
                    .SetProperty(t => t.EncargadoId, tarea.EncargadoActual));

            context.MovimientosIncidente.Add(new MovimientoIncidente
            {
                IncidenteId = incidenteId.Value,
                Tipo = TipoMovimiento.CambioDeEstado,
                AutorId = tarea.EncargadoActual,
                Descripcion = Combinar(
                    $"La tarea \"{tarea.Nombre}\" pasó de {tarea.Estado.GetDisplayName()} a {datos.Estado.GetDisplayName()}.",
                    datos.Observaciones)
            });
            await context.SaveChangesAsync();
            await transaccion.CommitAsync();

            return Resultado.Ok();
        }

        // ---------------------------------------------------------------------
        //  Apoyo
        // ---------------------------------------------------------------------

        // Con propiedades y no con constructor: EF traduce un OrderBy o un Select posterior sobre
        // propiedades inicializadas, pero no sobre los parámetros de un constructor.
        private sealed class Cabecera
        {
            public int Id { get; init; }
            public DateTime Fecha { get; init; }
            public string Descripcion { get; init; } = string.Empty;
            public CategoriaIncidente Categoria { get; init; }
            public EstadoIncidente Estado { get; init; }
            public TipoDeIncidente Tipo { get; init; }
            public string ObjetoAfectado { get; init; } = string.Empty;
            public string SolicitanteApellido { get; init; } = string.Empty;
            public string SolicitanteNombre { get; init; } = string.Empty;
            public bool SolicitanteEsBombero { get; init; }
            public int EncargadoVigente { get; init; }
            public int CantidadFirmas { get; init; }
            public int CantidadTareas { get; init; }
        }

        private sealed record FilaDeTarea(
            int Id, string Nombre, string Descripcion, DateTime Fecha, EstadoTarea Estado, int? TareaPadreId,
            string DependenciaNombre, int EncargadoGuardado, int EncargadoDeLaDependencia);

        /// <summary>
        /// Los datos de cabecera de cada incidente, con su encargado vigente: el actual del móvil o
        /// de la dependencia si no está resuelto (o el guardado, si el móvil se quedó sin
        /// encargado), y el que lo resolvió si lo está.
        /// </summary>
        private static IQueryable<Cabecera> ConsultarCabeceras(IQueryable<IncidenteBase> incidentes) =>
            incidentes
                .Select(i => new
                {
                    Incidente = i,
                    i.Solicitante.Usuario,
                    SolicitanteTipo = i.Solicitante.Tipo,
                    NumeroMovil = i is IncidenteMovil ? ((IncidenteMovil)i).Vehiculo.NumeroMovil : null,
                    NombreDependencia = i is IncidenteDependencia ? ((IncidenteDependencia)i).Dependencia.NombreDependencia : null,
                    EncargadoDelObjeto = i is IncidenteMovil
                        ? ((IncidenteMovil)i).Vehiculo.EncargadoId
                        : i is IncidenteDependencia ? (int?)((IncidenteDependencia)i).Dependencia.EncargadoId : null,
                    CantidadTareas = i.Tareas.Count
                })
                .Select(x => new Cabecera
                {
                    Id = x.Incidente.Id,
                    Fecha = x.Incidente.Fecha,
                    Descripcion = x.Incidente.Descripcion,
                    Categoria = x.Incidente.Categoria,
                    Estado = x.Incidente.Estado,
                    Tipo = x.Incidente.Tipo,
                    ObjetoAfectado = x.Incidente.Tipo == TipoDeIncidente.Movil
                        ? (x.NumeroMovil == null || x.NumeroMovil == "" ? "Móvil sin número" : "Móvil " + x.NumeroMovil)
                        : (x.NombreDependencia ?? "Dependencia"),
                    SolicitanteApellido = x.Usuario.Apellido,
                    SolicitanteNombre = x.Usuario.Nombre,
                    SolicitanteEsBombero = x.SolicitanteTipo == TipoFicha.Bombero,
                    EncargadoVigente = x.Incidente.Estado == EstadoIncidente.Aprobado || x.Incidente.Estado == EstadoIncidente.Desaprobado
                        ? x.Incidente.EncargadoId
                        : x.EncargadoDelObjeto ?? x.Incidente.EncargadoId,
                    CantidadFirmas = x.Incidente.CantidadFirmas,
                    CantidadTareas = x.CantidadTareas
                });

        /// <summary>
        /// Bloquea la fila del incidente hasta el fin de la transacción y devuelve su estado, o
        /// <c>null</c> si no existe. Aprobar, rechazar, derivar y cambiar una tarea la bloquean
        /// primero, así se hacen de a una por incidente y lo que comprueban no cambia antes de guardar.
        /// </summary>
        private static async Task<EstadoIncidente?> BloquearIncidenteAsync(BomberosDbContext context, int incidenteId)
        {
            var estado = await context.Database
                .SqlQuery<string>($"SELECT Estado AS Value FROM Incidentes WHERE Id = {incidenteId} FOR UPDATE")
                .ToListAsync();
            return estado.Count == 0 ? null : Enum.Parse<EstadoIncidente>(estado[0]);
        }

        /// <summary>
        /// <c>null</c> si quien tiene la sesión es el encargado indicado; si no, el problema que
        /// corta la operación. La pantalla oculta las acciones a quien no corresponde, pero la
        /// autoridad es este servicio.
        /// </summary>
        private static Problema? ExigirEncargado(Actuante? actuante, int encargadoId, string accion)
        {
            return actuante is not null && actuante.Fichas.Contains(encargadoId)
                ? null
                : Problema.SinPermiso(CodigosDeIncidentes.NoEsEncargado, $"Solo el encargado puede {accion}.");
        }

        private static async Task<Dictionary<int, string>> NombresDeFichasAsync(BomberosDbContext context, IEnumerable<int> fichas)
        {
            var ids = fichas.Distinct().ToList();
            return await context.Fichas
                .AsNoTracking()
                .Where(f => ids.Contains(f.FichaId))
                .Select(f => new { f.FichaId, f.Usuario.Apellido, f.Usuario.Nombre })
                .ToDictionaryAsync(f => f.FichaId, f => Formatear(f.Apellido, f.Nombre));
        }

        private static string Nombre(Dictionary<int, string> nombres, int fichaId) =>
            nombres.TryGetValue(fichaId, out var nombre) ? nombre : "—";

        private static string Formatear(string? apellido, string? nombre) =>
            string.IsNullOrWhiteSpace(apellido) ? nombre ?? "—" : $"{apellido}, {nombre}";

        private static bool EstaResuelto(EstadoIncidente estado) =>
            estado is EstadoIncidente.Aprobado or EstadoIncidente.Desaprobado;

        private static bool EstaAbierta(EstadoTarea estado) =>
            estado is EstadoTarea.Pendiente or EstadoTarea.EnProceso;

        private static string Combinar(string detalle, string? observaciones) =>
            string.IsNullOrWhiteSpace(observaciones) ? detalle : $"{detalle} {observaciones.Trim()}";

        private static Problema TareaNoEncontrada() =>
            Problema.NoEncontrado(CodigosDeIncidentes.TareaNoEncontrada, "No se encontró la tarea.");

        private static Problema NoEncontrado() =>
            Problema.NoEncontrado(CodigosDeIncidentes.NoEncontrado, "No se encontró el incidente.");

        private static Problema YaResuelto(EstadoIncidente estado) =>
            Problema.ReglaDeNegocio(CodigosDeIncidentes.YaResuelto,
                $"El incidente ya fue resuelto ({estado.GetDisplayName()}) y no admite cambios.");

        private static Problema TareasAbiertas(int cantidad) =>
            Problema.ReglaDeNegocio(CodigosDeIncidentes.TareasAbiertas,
                cantidad == 1
                    ? "El incidente tiene una tarea abierta: se resuelve cuando su encargado la cierre."
                    : $"El incidente tiene {cantidad} tareas abiertas: se resuelve cuando sus encargados las cierren.");
    }
}
