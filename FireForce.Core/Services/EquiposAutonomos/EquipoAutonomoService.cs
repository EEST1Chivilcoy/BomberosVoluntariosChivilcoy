using FireForce.Client.Services;
using FireForce.Core.Services.Comun;
using FireForce.Data;
using FireForce.Data.Models.Grupos.Dependencias.EquiposAutonomos;
using FireForce.Shared.DTOs.EquiposAutonomos;
using FireForce.Shared.Enums;
using FireForce.Shared.Extensions;
using FireForce.Shared.Resultados;
using FireForce.Shared.Services;
using FireForce.Shared.Validacion;
using Microsoft.EntityFrameworkCore;

namespace FireForce.Core.Services.EquiposAutonomos
{
    /// <inheritdoc cref="IEquipoAutonomoService"/>
    /// <remarks>
    /// La edición y los movimientos bloquean primero la fila del equipo, así se hacen de a uno:
    /// un movimiento se controla contra el estado que el equipo tiene de verdad, no contra el que
    /// mostraba la pantalla.
    /// </remarks>
    public class EquipoAutonomoService : IEquipoAutonomoService
    {
        private const string SinDestino = "N/A";

        private readonly IDbContextFactory<BomberosDbContext> _fabrica;
        private readonly IUsuarioActual _usuarioActual;
        private readonly ILogger<EquipoAutonomoService> _logger;

        public EquipoAutonomoService(IDbContextFactory<BomberosDbContext> fabrica, IUsuarioActual usuarioActual, ILogger<EquipoAutonomoService> logger)
        {
            _fabrica = fabrica;
            _usuarioActual = usuarioActual;
            _logger = logger;
        }

        public async Task<IReadOnlyList<EquipoAutonomoParaLista>> ObtenerTodosAsync()
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            var filas = await context.EquiposAutonomos
                .AsNoTracking()
                .OrderBy(e => e.EquipoAutonomoId)
                .Select(e => new
                {
                    e.EquipoAutonomoId,
                    e.NroSerie,
                    e.Marca,
                    e.Modelo,
                    e.TipoMaterial,
                    e.Estado,
                    // El destino del último movimiento, como lo mostraba la pantalla anterior.
                    AsignadoA = e.Movimientos
                        .OrderByDescending(m => m.FechaMovimiento)
                        .ThenByDescending(m => m.MovimientoEquipoAutonomoId)
                        .Select(m => m.VehiculoDestino!.NumeroMovil ?? m.DependenciaDestino!.NombreDependencia ?? m.OtroDestino)
                        .FirstOrDefault()
                })
                .ToListAsync();

            return filas
                .Select(f => new EquipoAutonomoParaLista(
                    f.EquipoAutonomoId, f.NroSerie, f.Marca, f.Modelo, f.TipoMaterial, f.Estado, PrimeroConTexto(f.AsignadoA)))
                .ToList();
        }

        public async Task<Resultado<DatosDeEquipoAutonomo>> ObtenerParaEditarAsync(int id)
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            var datos = await context.EquiposAutonomos
                .AsNoTracking()
                .Where(e => e.EquipoAutonomoId == id)
                .Select(e => new DatosDeEquipoAutonomo
                {
                    NroSerie = e.NroSerie,
                    NroTubo = e.NroTubo,
                    Marca = e.Marca,
                    Modelo = e.Modelo,
                    TipoMaterial = e.TipoMaterial,
                    UltimaFechaPruebaHidraulica = e.UltimaFechaPruebaHidraulica,
                    FechaVencimientoPruebaHidraulica = e.FechaVencimientoPruebaHidraulica,
                    UltimaFechaAlAbrir = e.UltimaFechaPruebaHidraulica,
                    VencimientoAlAbrir = e.FechaVencimientoPruebaHidraulica
                })
                .FirstOrDefaultAsync();

            if (datos is null)
                return NoEncontrado();

            return Resultado.ConValor(datos);
        }

        public async Task<Resultado<int>> AgregarAsync(DatosDeEquipoAutonomo datos)
        {
            ArgumentNullException.ThrowIfNull(datos);

            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            var equipo = new EquipoAutonomo
            {
                NroSerie = datos.NroSerie!,
                NroTubo = datos.NroTubo,
                Marca = datos.Marca,
                Modelo = datos.Modelo,
                TipoMaterial = datos.TipoMaterial,
                UltimaFechaPruebaHidraulica = datos.UltimaFechaPruebaHidraulica,
                FechaVencimientoPruebaHidraulica = datos.FechaVencimientoPruebaHidraulica!.Value,
                Estado = TipoEstadoEquipoAutonomo.Stock
            };

            await using var context = await _fabrica.CreateDbContextAsync();
            context.EquiposAutonomos.Add(equipo);
            await context.SaveChangesAsync();

            await RegistrarAutoriaAsync("dio de alta", equipo.EquipoAutonomoId);

            return Resultado.ConValor(equipo.EquipoAutonomoId);
        }

        public async Task<Resultado> EditarAsync(int id, DatosDeEquipoAutonomo datos)
        {
            ArgumentNullException.ThrowIfNull(datos);

            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            await using var context = await _fabrica.CreateDbContextAsync();
            await using var transaccion = await context.Database.BeginTransactionAsync();

            if (!await BloquearEquipoAsync(context, id))
                return NoEncontrado();

            var equipo = await context.EquiposAutonomos.FirstAsync(e => e.EquipoAutonomoId == id);

            // Devolver al stock un equipo en prueba hidráulica cambia sus fechas: un formulario
            // abierto antes de ese movimiento no las pisa. Sin las fechas leídas (un llamador que no
            // las manda) no hay con qué comparar, y se guarda como antes.
            if (datos.VencimientoAlAbrir is not null &&
                (equipo.UltimaFechaPruebaHidraulica != datos.UltimaFechaAlAbrir ||
                 equipo.FechaVencimientoPruebaHidraulica != datos.VencimientoAlAbrir))
            {
                return Problema.Conflicto(
                    CodigosDeEquiposAutonomos.FechasCambiadas,
                    "Las fechas de prueba hidráulica cambiaron mientras tanto. Revisalas y volvé a guardar.",
                    nameof(DatosDeEquipoAutonomo.FechaVencimientoPruebaHidraulica));
            }

            equipo.NroSerie = datos.NroSerie!;
            equipo.NroTubo = datos.NroTubo;
            equipo.Marca = datos.Marca;
            equipo.Modelo = datos.Modelo;
            equipo.TipoMaterial = datos.TipoMaterial;
            equipo.UltimaFechaPruebaHidraulica = datos.UltimaFechaPruebaHidraulica;
            equipo.FechaVencimientoPruebaHidraulica = datos.FechaVencimientoPruebaHidraulica!.Value;

            await context.SaveChangesAsync();
            await transaccion.CommitAsync();

            await RegistrarAutoriaAsync("editó", id);

            return Resultado.Ok();
        }

        public async Task<Resultado<EquipoParaMovimiento>> ObtenerParaMovimientoAsync(int id)
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            var equipo = await context.EquiposAutonomos
                .AsNoTracking()
                .Where(e => e.EquipoAutonomoId == id)
                .Select(e => new EquipoParaMovimiento(e.EquipoAutonomoId, e.NroSerie, e.Estado))
                .FirstOrDefaultAsync();

            if (equipo is null)
                return NoEncontrado();

            return Resultado.ConValor(equipo);
        }

        public async Task<IReadOnlyList<MovimientoDeEquipoParaLista>> ObtenerMovimientosAsync(int equipoId)
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            var filas = await context.MovimientosEquiposAutonomos
                .AsNoTracking()
                .Where(m => m.EquipoAutonomoId == equipoId)
                .OrderByDescending(m => m.FechaMovimiento)
                .ThenByDescending(m => m.MovimientoEquipoAutonomoId)
                .Select(m => new
                {
                    m.MovimientoEquipoAutonomoId,
                    m.FechaMovimiento,
                    m.AgenteAnterior,
                    m.EstadoNuevo,
                    Dependencia = m.DependenciaDestino!.NombreDependencia,
                    Unidad = m.VehiculoDestino!.NumeroMovil,
                    m.OtroDestino
                })
                .ToListAsync();

            return filas
                .Select(f => new MovimientoDeEquipoParaLista(
                    f.MovimientoEquipoAutonomoId,
                    f.FechaMovimiento,
                    PrimeroConTexto(f.AgenteAnterior),
                    f.EstadoNuevo,
                    PrimeroConTexto(f.Dependencia, f.Unidad, f.OtroDestino)))
                .ToList();
        }

        public async Task<Resultado> RegistrarMovimientoAsync(int equipoId, DatosDeMovimientoDeEquipo datos)
        {
            ArgumentNullException.ThrowIfNull(datos);

            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            var cuenta = await _usuarioActual.ObtenerAsync();
            if (cuenta?.FichaDeBombero is not { } bombero)
                return SinFichaDeBombero();

            var estadoNuevo = datos.EstadoNuevo!.Value;

            await using var context = await _fabrica.CreateDbContextAsync();
            await using var transaccion = await context.Database.BeginTransactionAsync();

            if (!await BloquearEquipoAsync(context, equipoId))
                return NoEncontrado();

            var equipo = await context.EquiposAutonomos.FirstAsync(e => e.EquipoAutonomoId == equipoId);
            var estadoAnterior = equipo.Estado;

            if (datos.EstadoAlAbrir is { } estadoAlAbrir && estadoAlAbrir != estadoAnterior)
            {
                return Problema.Conflicto(
                    CodigosDeEquiposAutonomos.EstadoCambiado,
                    $"El equipo cambió de estado mientras tanto: ahora está en {estadoAnterior.GetDisplayName()}. Revisá el movimiento.",
                    nameof(DatosDeMovimientoDeEquipo.EstadoNuevo));
            }

            if (!MovimientosDeEquipoAutonomo.Permitidos(estadoAnterior).Contains(estadoNuevo))
            {
                return Problema.ReglaDeNegocio(
                    CodigosDeEquiposAutonomos.MovimientoNoPermitido,
                    "El equipo está en prueba hidráulica: solo puede darse de baja o devolverse al stock.",
                    nameof(DatosDeMovimientoDeEquipo.EstadoNuevo));
            }

            var pideVencimiento = MovimientosDeEquipoAutonomo.PideVencimiento(estadoAnterior, estadoNuevo);
            if (pideVencimiento && datos.FechaVencimientoPruebaHidraulica is null)
            {
                return Problema.ReglaDeNegocio(
                    CodigosDeEquiposAutonomos.VencimientoObligatorio,
                    "Ingresá la fecha de vencimiento de la prueba hidráulica para devolver el equipo al stock.",
                    nameof(DatosDeMovimientoDeEquipo.FechaVencimientoPruebaHidraulica));
            }

            // Solo un destino, y solo en los movimientos que lo llevan.
            int? dependenciaId = null, vehiculoId = null;
            string? otroDestino = null;
            if (MovimientosDeEquipoAutonomo.LlevaDestino(estadoNuevo))
            {
                switch (datos.TipoDestino)
                {
                    case TipoDeDestinoDeEquipo.Dependencia:
                        dependenciaId = datos.DependenciaId;
                        if (!await context.Dependencias.AnyAsync(d => d.DependenciaId == dependenciaId))
                            return DestinoInexistente(nameof(DatosDeMovimientoDeEquipo.DependenciaId));
                        break;
                    case TipoDeDestinoDeEquipo.Unidad:
                        vehiculoId = datos.VehiculoId;
                        if (!await context.VehiculoSalidas.AnyAsync(v => v.VehiculoId == vehiculoId))
                            return DestinoInexistente(nameof(DatosDeMovimientoDeEquipo.VehiculoId));
                        break;
                    default:
                        otroDestino = datos.OtroDestino!.Trim();
                        break;
                }
            }

            // El origen es el destino del movimiento anterior, como lo guardaba el servicio anterior.
            var ultimo = await context.MovimientosEquiposAutonomos
                .AsNoTracking()
                .Where(m => m.EquipoAutonomoId == equipoId)
                .OrderByDescending(m => m.FechaMovimiento)
                .ThenByDescending(m => m.MovimientoEquipoAutonomoId)
                .Select(m => new
                {
                    Dependencia = m.DependenciaDestino!.NombreDependencia,
                    Unidad = m.VehiculoDestino!.NumeroMovil,
                    m.OtroDestino
                })
                .FirstOrDefaultAsync();
            var origen = ultimo is null ? SinDestino : PrimeroConTexto(ultimo.Dependencia, ultimo.Unidad, ultimo.OtroDestino);

            var ahora = DateTime.Now;
            context.MovimientosEquiposAutonomos.Add(new MovimientoEquipoAutonomo
            {
                EquipoAutonomoId = equipoId,
                EncargadoId = bombero.FichaId,
                FechaMovimiento = ahora,
                EstadoAnterior = estadoAnterior,
                EstadoNuevo = estadoNuevo,
                AgenteAnterior = origen,
                DependenciaDestinoId = dependenciaId,
                VehiculoDestinoId = vehiculoId,
                OtroDestino = otroDestino
            });

            equipo.Estado = estadoNuevo;
            if (pideVencimiento)
            {
                equipo.UltimaFechaPruebaHidraulica = ahora;
                equipo.FechaVencimientoPruebaHidraulica = datos.FechaVencimientoPruebaHidraulica!.Value;
            }

            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ErroresDeBase.EsReferenciaInexistente(ex))
            {
                // El destino o la ficha del encargado se borró entre la comprobación y el guardado:
                // se averigua cuál con un contexto nuevo (este tiene el alta que falló).
                await using var otro = await _fabrica.CreateDbContextAsync();
                if (dependenciaId is int d && !await otro.Dependencias.AnyAsync(x => x.DependenciaId == d))
                    return DestinoInexistente(nameof(DatosDeMovimientoDeEquipo.DependenciaId));
                if (vehiculoId is int v && !await otro.VehiculoSalidas.AnyAsync(x => x.VehiculoId == v))
                    return DestinoInexistente(nameof(DatosDeMovimientoDeEquipo.VehiculoId));
                return SinFichaDeBombero();
            }
            await transaccion.CommitAsync();

            _logger.LogInformation(
                "El usuario {Actor} registró un movimiento del equipo autónomo {EquipoId}: {EstadoAnterior} a {EstadoNuevo}.",
                cuenta.UsuarioId, equipoId, estadoAnterior, estadoNuevo);

            return Resultado.Ok();
        }

        /// <summary>
        /// Bloquea la fila del equipo hasta el fin de la transacción, así la edición y los
        /// movimientos del mismo equipo se hacen de a uno. Devuelve <c>false</c> si no existe.
        /// </summary>
        private static async Task<bool> BloquearEquipoAsync(BomberosDbContext context, int id)
        {
            var filas = await context.Database
                .SqlQuery<int>($"SELECT EquipoAutonomoId AS Value FROM EquiposAutonomos WHERE EquipoAutonomoId = {id} FOR UPDATE")
                .ToListAsync();
            return filas.Count > 0;
        }

        /// <summary>El primer texto no vacío, o "N/A".</summary>
        private static string PrimeroConTexto(params string?[] textos) =>
            textos.FirstOrDefault(t => !string.IsNullOrWhiteSpace(t)) ?? SinDestino;

        // La entidad no tiene columna de autor: quién hizo el cambio queda en el registro.
        private async Task RegistrarAutoriaAsync(string accion, int equipoId)
        {
            var actor = await _usuarioActual.ObtenerAsync();
            _logger.LogInformation("El usuario {Actor} {Accion} el equipo autónomo {EquipoId}.", actor?.UsuarioId, accion, equipoId);
        }

        private static Problema NoEncontrado() =>
            Problema.NoEncontrado(CodigosDeEquiposAutonomos.NoEncontrado, "No se encontró el equipo autónomo.");

        private static Problema SinFichaDeBombero() =>
            Problema.ReglaDeNegocio(
                CodigosDeEquiposAutonomos.SinFichaDeBombero,
                "No se puede registrar el movimiento: tu cuenta no tiene una ficha de bombero, y el movimiento necesita un encargado.");

        private static Problema DestinoInexistente(string campo) =>
            Problema.ReglaDeNegocio(
                CodigosDeEquiposAutonomos.DestinoInexistente,
                "El destino elegido ya no existe. Elegí otro.",
                campo);
    }
}
