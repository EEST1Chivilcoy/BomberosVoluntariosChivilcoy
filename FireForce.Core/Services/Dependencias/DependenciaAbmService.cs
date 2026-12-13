using FireForce.Client.Services;
using FireForce.Core.Services.Comun;
using FireForce.Data;
using FireForce.Data.Models.Grupos.Dependencias;
using FireForce.Shared.DTOs.Dependencias;
using FireForce.Shared.DTOs.Selectores;
using FireForce.Shared.Resultados;
using FireForce.Shared.Services;
using FireForce.Shared.Validacion;
using Microsoft.EntityFrameworkCore;

namespace FireForce.Core.Services.Dependencias
{
    /// <inheritdoc cref="IDependenciaAbmService"/>
    public class DependenciaAbmService : IDependenciaAbmService
    {
        private readonly IDbContextFactory<BomberosDbContext> _fabrica;
        private readonly IUsuarioActual _usuarioActual;
        private readonly ILogger<DependenciaAbmService> _logger;

        public DependenciaAbmService(IDbContextFactory<BomberosDbContext> fabrica, IUsuarioActual usuarioActual, ILogger<DependenciaAbmService> logger)
        {
            _fabrica = fabrica;
            _usuarioActual = usuarioActual;
            _logger = logger;
        }

        public async Task<IReadOnlyList<DependenciaParaLista>> ObtenerTodasAsync()
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            return await context.Dependencias
                .AsNoTracking()
                .OrderBy(d => d.NombreDependencia)
                .Select(d => new DependenciaParaLista(
                    d.DependenciaId,
                    d.NombreDependencia,
                    d.EncargadoId,
                    d.Encargado.Usuario.Apellido + ", " + d.Encargado.Usuario.Nombre,
                    d.Bomberos.Count))
                .ToListAsync();
        }

        public async Task<Resultado<DatosDeDependencia>> ObtenerParaEditarAsync(int id)
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            var datos = await context.Dependencias
                .AsNoTracking()
                .Where(d => d.DependenciaId == id)
                .Select(d => new DatosDeDependencia { Nombre = d.NombreDependencia, EncargadoId = d.EncargadoId })
                .FirstOrDefaultAsync();

            return datos is null ? NoEncontrada() : Resultado.ConValor(datos);
        }

        public async Task<Resultado<DependenciaDetalle>> ObtenerDetalleAsync(int id)
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            var dependencia = await context.Dependencias
                .AsNoTracking()
                .Where(d => d.DependenciaId == id)
                .Select(d => new
                {
                    d.DependenciaId,
                    d.NombreDependencia,
                    d.EncargadoId,
                    d.Encargado.Usuario.Apellido,
                    d.Encargado.Usuario.Nombre,
                })
                .FirstOrDefaultAsync();
            if (dependencia is null)
                return NoEncontrada();

            var integrantes = await context.BomberosPorDependencia
                .AsNoTracking()
                .Where(bd => bd.DependenciaId == id)
                .OrderBy(bd => bd.Bombero!.Usuario.Apellido)
                .ThenBy(bd => bd.Bombero!.Usuario.Nombre)
                .Select(bd => new IntegranteDeDependencia(
                    bd.Bombero!.FichaId,
                    bd.Bombero.NumeroLegajo,
                    bd.Bombero.Usuario.Apellido + ", " + bd.Bombero.Usuario.Nombre))
                .ToListAsync();

            return Resultado.ConValor(new DependenciaDetalle(
                dependencia.DependenciaId,
                dependencia.NombreDependencia,
                dependencia.EncargadoId,
                $"{dependencia.Apellido}, {dependencia.Nombre}",
                integrantes));
        }

        public async Task<Resultado<IReadOnlyList<BomberoParaSelector>>> ObtenerCandidatosAsync(int id)
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            var encargadoId = await context.Dependencias
                .Where(d => d.DependenciaId == id)
                .Select(d => (int?)d.EncargadoId)
                .FirstOrDefaultAsync();
            if (encargadoId is null)
                return NoEncontrada();

            IReadOnlyList<BomberoParaSelector> candidatos = await context.Bomberos
                .AsNoTracking()
                .Where(b => b.FichaId != encargadoId
                    && !context.BomberosPorDependencia.Any(bd => bd.DependenciaId == id && bd.BomberoId == b.FichaId))
                .OrderBy(b => b.Usuario.Apellido)
                .ThenBy(b => b.Usuario.Nombre)
                .Select(b => new BomberoParaSelector(b.FichaId, b.NumeroLegajo, b.Usuario.Nombre, b.Usuario.Apellido, b.Grado, b.Estado))
                .ToListAsync();

            return Resultado.ConValor(candidatos);
        }

        public async Task<Resultado<int>> AgregarAsync(DatosDeDependencia datos)
        {
            ArgumentNullException.ThrowIfNull(datos);

            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            await using var context = await _fabrica.CreateDbContextAsync();

            var encargadoId = datos.EncargadoId!.Value;
            if (!await context.Bomberos.AnyAsync(b => b.FichaId == encargadoId))
                return EncargadoInexistente();

            var dependencia = new Dependencia
            {
                NombreDependencia = datos.Nombre!.Trim(),
                EncargadoId = encargadoId,
            };
            context.Dependencias.Add(dependencia);
            await context.SaveChangesAsync();

            await RegistrarAutoriaAsync("dio de alta", dependencia.DependenciaId);
            return Resultado.ConValor(dependencia.DependenciaId);
        }

        public async Task<Resultado> EditarAsync(int id, DatosDeDependencia datos)
        {
            ArgumentNullException.ThrowIfNull(datos);

            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            await using var context = await _fabrica.CreateDbContextAsync();
            await using var transaccion = await context.Database.BeginTransactionAsync();

            if (!await BloquearDependenciaAsync(context, id))
                return NoEncontrada();

            var encargadoId = datos.EncargadoId!.Value;
            if (!await context.Bomberos.AnyAsync(b => b.FichaId == encargadoId))
                return EncargadoInexistente();

            var dependencia = await context.Dependencias.FirstAsync(d => d.DependenciaId == id);
            dependencia.NombreDependencia = datos.Nombre!.Trim();
            dependencia.EncargadoId = encargadoId;
            await context.SaveChangesAsync();

            // El encargado no figura además como integrante: si lo era, deja de serlo.
            await context.BomberosPorDependencia
                .Where(bd => bd.DependenciaId == id && bd.BomberoId == encargadoId)
                .ExecuteDeleteAsync();

            await transaccion.CommitAsync();

            await RegistrarAutoriaAsync("editó", id);
            return Resultado.Ok();
        }

        public async Task<Resultado> EliminarAsync(int id)
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            await using var transaccion = await context.Database.BeginTransactionAsync();

            if (!await BloquearDependenciaAsync(context, id))
                return NoEncontrada();

            // Los incidentes, las tareas y los movimientos de equipos conservan su dependencia.
            var enUso = await context.IncidentesDependencias.AnyAsync(i => i.DependenciaId == id)
                || await context.Tareas.AnyAsync(t => t.DependenciaId == id)
                || await context.MovimientosEquiposAutonomos.AnyAsync(m => m.DependenciaDestinoId == id);
            if (enUso)
                return EnUso();

            try
            {
                // Con la fila bloqueada no puede desaparecer antes de este borrado.
                context.Dependencias.Remove(await context.Dependencias.FirstAsync(d => d.DependenciaId == id));
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ErroresDeBase.EsRegistroEnUso(ex))
            {
                return EnUso();
            }

            await transaccion.CommitAsync();

            await RegistrarAutoriaAsync("eliminó", id);
            return Resultado.Ok();
        }

        public async Task<Resultado> AgregarIntegrantesAsync(int id, IReadOnlyCollection<int> bomberoIds)
        {
            ArgumentNullException.ThrowIfNull(bomberoIds);

            var ids = bomberoIds.Distinct().ToList();
            if (ids.Count == 0)
                return Problema.Validacion(
                    new Dictionary<string, string[]> { [string.Empty] = new[] { "Elegí al menos un bombero." } });

            await using var context = await _fabrica.CreateDbContextAsync();
            await using var transaccion = await context.Database.BeginTransactionAsync();

            // Bloquea la dependencia: así no se suma como integrante a quien otra operación está
            // poniendo de encargado en ese momento.
            if (!await BloquearDependenciaAsync(context, id))
                return NoEncontrada();

            var encargadoId = await context.Dependencias
                .Where(d => d.DependenciaId == id)
                .Select(d => d.EncargadoId)
                .FirstAsync();

            if (ids.Contains(encargadoId))
                return Problema.ReglaDeNegocio(CodigosDeDependencias.EncargadoComoIntegrante,
                    "El encargado de la dependencia no se suma además como integrante.");

            var existentes = await context.Bomberos.CountAsync(b => ids.Contains(b.FichaId));
            if (existentes != ids.Count)
                return Problema.ReglaDeNegocio(CodigosDeDependencias.BomberoInexistente,
                    "Uno de los bomberos elegidos ya no existe.");

            if (await context.BomberosPorDependencia.AnyAsync(bd => bd.DependenciaId == id && ids.Contains(bd.BomberoId!.Value)))
                return YaEsIntegrante();

            context.BomberosPorDependencia.AddRange(ids.Select(bomberoId => new BomberoDependencia { DependenciaId = id, BomberoId = bomberoId }));
            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ErroresDeBase.EsValorRepetido(ex))
            {
                return YaEsIntegrante();
            }

            await transaccion.CommitAsync();

            var actor = await _usuarioActual.ObtenerAsync();
            _logger.LogInformation("El usuario {Actor} sumó a los bomberos {BomberoIds} a la dependencia {DependenciaId}.",
                actor?.UsuarioId, ids, id);
            return Resultado.Ok();
        }

        public async Task<Resultado> QuitarIntegranteAsync(int id, int bomberoId)
        {
            await using var context = await _fabrica.CreateDbContextAsync();

            if (!await context.Dependencias.AnyAsync(d => d.DependenciaId == id))
                return NoEncontrada();

            var quitados = await context.BomberosPorDependencia
                .Where(bd => bd.DependenciaId == id && bd.BomberoId == bomberoId)
                .ExecuteDeleteAsync();
            if (quitados == 0)
                return Problema.NoEncontrado(CodigosDeDependencias.NoEsIntegrante, "El bombero ya no integra la dependencia.");

            var actor = await _usuarioActual.ObtenerAsync();
            _logger.LogInformation("El usuario {Actor} quitó al bombero {BomberoId} de la dependencia {DependenciaId}.",
                actor?.UsuarioId, bomberoId, id);
            return Resultado.Ok();
        }

        /// <summary>
        /// Bloquea la fila de la dependencia hasta el fin de la transacción, así las operaciones
        /// sobre la misma dependencia se hacen de a una. Devuelve <c>false</c> si no existe.
        /// </summary>
        private static async Task<bool> BloquearDependenciaAsync(BomberosDbContext context, int id)
        {
            var filas = await context.Database
                .SqlQuery<int>($"SELECT DependenciaId AS Value FROM Dependencias WHERE DependenciaId = {id} FOR UPDATE")
                .ToListAsync();
            return filas.Count > 0;
        }

        // La entidad no tiene columna de autor: quién hizo el cambio queda en el registro.
        private async Task RegistrarAutoriaAsync(string accion, int dependenciaId)
        {
            var actor = await _usuarioActual.ObtenerAsync();
            _logger.LogInformation("El usuario {Actor} {Accion} la dependencia {DependenciaId}.", actor?.UsuarioId, accion, dependenciaId);
        }

        private static Problema NoEncontrada() =>
            Problema.NoEncontrado(CodigosDeDependencias.NoEncontrada, "No se encontró la dependencia.");

        private static Problema EncargadoInexistente() =>
            Problema.ReglaDeNegocio(CodigosDeDependencias.EncargadoInexistente, "El bombero elegido como encargado ya no existe.",
                nameof(DatosDeDependencia.EncargadoId));

        private static Problema EnUso() =>
            Problema.Conflicto(CodigosDeDependencias.EnUso,
                "La dependencia tiene incidentes, tareas o movimientos de equipos registrados y no se puede eliminar.");

        private static Problema YaEsIntegrante() =>
            Problema.Conflicto(CodigosDeDependencias.YaEsIntegrante, "Uno de los bomberos elegidos ya integra la dependencia.");
    }
}
