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
            int EncargadoDeTarea(FilaDeTarea t) => resuelto ? t.EncargadoGuardado : t.EncargadoDeLaDependencia;

            var nombres = await NombresDeFichasAsync(context,
                tareas.Select(EncargadoDeTarea)
                    .Concat(movimientos.Select(m => m.AutorId))
                    .Append(cabecera.EncargadoVigente));

            var actuante = await ObtenerActuanteAsync();
            bool EsDelActuante(int fichaId) => actuante?.Fichas.Contains(fichaId) == true;

            var abiertas = tareas.Count(t => EstaAbierta(t.Estado));
            var esEncargado = !resuelto && EsDelActuante(cabecera.EncargadoVigente);

            var porPadre = tareas.ToLookup(t => tareas.Any(p => p.Id == t.TareaPadreId) ? t.TareaPadreId : null);
            IReadOnlyList<TareaDeIncidente> Arbol(int? padreId) => porPadre[padreId]
                .Select(t => new TareaDeIncidente(
                    t.Id, t.Nombre, t.Descripcion, t.Fecha, t.Estado, t.DependenciaNombre,
                    Nombre(nombres, EncargadoDeTarea(t)),
                    PuedeGestionar: !resuelto && EsDelActuante(EncargadoDeTarea(t)),
                    Arbol(t.Id)))
                .ToList();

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
                Arbol(null),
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

            var incidente = await context.Incidentes
                .AsNoTracking()
                .Where(i => i.Id == incidenteId)
                .Select(i => new { i.Id, i.Estado, i.Categoria, i.SolicitanteId, SolicitanteTipo = i.Solicitante.Tipo })
                .FirstOrDefaultAsync();
            if (incidente is null)
                return NoEncontrado();
            if (EstaResuelto(incidente.Estado))
                return YaResuelto(incidente.Estado);

            var encargadoId = await EncargadoVigenteDelIncidenteAsync(context, incidenteId);
            if (await ExigirEncargadoAsync(encargadoId, aprobar ? "aprobar el incidente" : "rechazar el incidente") is { } sinPermiso)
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
                if (incidente.SolicitanteTipo != TipoFicha.Bombero)
                    return Problema.ReglaDeNegocio(CodigosDeIncidentes.FirmasSoloBomberos,
                        "Solo se otorgan firmas a un bombero.", nameof(DatosDeResolucion.CantidadFirmas));
            }

            var estadoNuevo = aprobar ? EstadoIncidente.Aprobado : EstadoIncidente.Desaprobado;

            // El cambio de estado se guarda solo si el incidente sigue sin resolver y sin tareas
            // abiertas: si otro lo resolvió o lo derivó mientras tanto, no se guarda nada. El
            // incidente queda registrado con el encargado que lo resolvió.
            await using var transaccion = await context.Database.BeginTransactionAsync();
            var actualizados = await context.Incidentes
                .Where(i => i.Id == incidenteId
                    && (i.Estado == EstadoIncidente.Pendiente || i.Estado == EstadoIncidente.EnProceso)
                    && !i.Tareas.Any(t => t.Estado == EstadoTarea.Pendiente || t.Estado == EstadoTarea.EnProceso))
                .ExecuteUpdateAsync(s => s
                    .SetProperty(i => i.Estado, estadoNuevo)
                    .SetProperty(i => i.CantidadFirmas, firmas)
                    .SetProperty(i => i.EncargadoId, encargadoId));
            if (actualizados == 0)
                return CambioConcurrente();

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

            var estado = await context.Incidentes
                .Where(i => i.Id == incidenteId)
                .Select(i => (EstadoIncidente?)i.Estado)
                .FirstOrDefaultAsync();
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
            // derivaciones, el encargado de la tarea que se deriva.
            int autorId;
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
                if (await ExigirEncargadoAsync(autorId, "derivar esta tarea") is { } sinPermiso)
                    return sinPermiso;
            }
            else
            {
                autorId = await EncargadoVigenteDelIncidenteAsync(context, incidenteId);
                if (await ExigirEncargadoAsync(autorId, "derivar el incidente") is { } sinPermiso)
                    return sinPermiso;
            }

            // Derivar pasa el incidente a "en proceso". La actualización solo vale si sigue sin
            // resolver: así una aprobación simultánea no deja una tarea abierta en un incidente cerrado.
            await using var transaccion = await context.Database.BeginTransactionAsync();
            var actualizados = await context.Incidentes
                .Where(i => i.Id == incidenteId
                    && (i.Estado == EstadoIncidente.Pendiente || i.Estado == EstadoIncidente.EnProceso))
                .ExecuteUpdateAsync(s => s.SetProperty(i => i.Estado, EstadoIncidente.EnProceso));
            if (actualizados == 0)
                return CambioConcurrente();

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

            var tarea = await context.Tareas
                .AsNoTracking()
                .Where(t => t.Id == tareaId)
                .Select(t => new
                {
                    t.Id, t.Nombre, t.Estado, t.IncidenteId,
                    EstadoDelIncidente = t.Incidente.Estado,
                    EncargadoActual = t.Dependencia.EncargadoId
                })
                .FirstOrDefaultAsync();
            if (tarea is null)
                return Problema.NoEncontrado(CodigosDeIncidentes.TareaNoEncontrada, "No se encontró la tarea.");
            if (EstaResuelto(tarea.EstadoDelIncidente))
                return YaResuelto(tarea.EstadoDelIncidente);

            if (await ExigirEncargadoAsync(tarea.EncargadoActual, "cambiar el estado de esta tarea") is { } sinPermiso)
                return sinPermiso;

            if (tarea.Estado == datos.Estado)
                return Resultado.Ok();

            // El cambio vale solo si el incidente sigue sin resolver; la tarea queda a nombre del
            // encargado que la gestionó.
            await using var transaccion = await context.Database.BeginTransactionAsync();
            var actualizadas = await context.Tareas
                .Where(t => t.Id == tareaId
                    && t.Estado == tarea.Estado
                    && (t.Incidente.Estado == EstadoIncidente.Pendiente || t.Incidente.Estado == EstadoIncidente.EnProceso))
                .ExecuteUpdateAsync(s => s
                    .SetProperty(t => t.Estado, datos.Estado)
                    .SetProperty(t => t.EncargadoId, tarea.EncargadoActual));
            if (actualizadas == 0)
                return CambioConcurrente();

            context.MovimientosIncidente.Add(new MovimientoIncidente
            {
                IncidenteId = tarea.IncidenteId,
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

        private static async Task<int> EncargadoVigenteDelIncidenteAsync(BomberosDbContext context, int incidenteId) =>
            await ConsultarCabeceras(context.Incidentes.AsNoTracking().Where(i => i.Id == incidenteId))
                .Select(c => c.EncargadoVigente)
                .FirstAsync();

        /// <summary>
        /// <c>null</c> si quien tiene la sesión es el encargado indicado; si no, el problema que
        /// corta la operación. La pantalla oculta las acciones a quien no corresponde, pero la
        /// autoridad es este servicio.
        /// </summary>
        private async Task<Problema?> ExigirEncargadoAsync(int encargadoId, string accion)
        {
            var actuante = await ObtenerActuanteAsync();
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

        private static Problema CambioConcurrente() =>
            Problema.Conflicto(CodigosDeIncidentes.CambioConcurrente,
                "El incidente cambió mientras tanto. Volvé a abrirlo para ver cómo quedó.");
    }
}
