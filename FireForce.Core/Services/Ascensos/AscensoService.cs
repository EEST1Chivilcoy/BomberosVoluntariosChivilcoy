using FireForce.Client.Services;
using FireForce.Data;
using FireForce.Data.Models.Fichas.Componentes;
using FireForce.Shared.DTOs.Ascensos;
using FireForce.Shared.Enums;
using FireForce.Shared.Extensions;
using FireForce.Shared.Resultados;
using FireForce.Shared.Services;
using FireForce.Shared.Validacion;
using Microsoft.EntityFrameworkCore;

namespace FireForce.Core.Services.Ascensos
{
    /// <inheritdoc cref="IAscensoService"/>
    public class AscensoService : IAscensoService
    {
        private readonly IDbContextFactory<BomberosDbContext> _fabrica;
        private readonly IUsuarioActual _usuarioActual;
        private readonly ILogger<AscensoService> _logger;

        public AscensoService(IDbContextFactory<BomberosDbContext> fabrica, IUsuarioActual usuarioActual, ILogger<AscensoService> logger)
        {
            _fabrica = fabrica;
            _usuarioActual = usuarioActual;
            _logger = logger;
        }

        /// <summary>
        /// El grado inmediatamente superior, o <c>null</c> si ya es el más alto o si el grado no
        /// existe en el escalafón. En <see cref="EscalafonJerarquico"/> el número más chico es el
        /// grado más alto y los valores son consecutivos.
        /// </summary>
        private static EscalafonJerarquico? GradoSiguiente(EscalafonJerarquico grado) =>
            grado is > EscalafonJerarquico.Jefe and <= EscalafonJerarquico.Aspirante ? grado - 1 : null;

        public async Task<IReadOnlyList<AscensoParaLista>> ObtenerTodosAsync()
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            return await context.AscensoBomberos
                .AsNoTracking()
                .OrderByDescending(a => a.FechaAscenso)
                .ThenByDescending(a => a.AscensoBomberoId)
                .Select(a => new AscensoParaLista(
                    a.AscensoBomberoId,
                    a.BomberoId,
                    a.PersonalAfectado.NumeroLegajo,
                    a.PersonalAfectado.Usuario.Apellido + ", " + a.PersonalAfectado.Usuario.Nombre,
                    a.FechaAscenso,
                    a.Descripcion,
                    a.GradoAntiguo,
                    a.GradoAscenso,
                    a.NumeroLibero,
                    a.NumeroActa))
                .ToListAsync();
        }

        public async Task<IReadOnlyList<BomberoParaAscenso>> ObtenerBomberosAsync()
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            var bomberos = await context.Bomberos
                .AsNoTracking()
                .OrderBy(b => b.Usuario.Apellido)
                .ThenBy(b => b.Usuario.Nombre)
                .Select(b => new { b.FichaId, b.NumeroLegajo, b.Usuario.Apellido, b.Usuario.Nombre, b.Grado })
                .ToListAsync();

            return bomberos
                .Select(b => new BomberoParaAscenso(b.FichaId, b.NumeroLegajo, $"{b.Apellido}, {b.Nombre}", b.Grado, GradoSiguiente(b.Grado)))
                .ToList();
        }

        public async Task<Resultado<int>> RegistrarAsync(DatosDeAscenso datos)
        {
            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            var fecha = datos.Fecha!.Value;
            if (fecha > DateOnly.FromDateTime(DateTime.Today))
                return Problema.ReglaDeNegocio(CodigosDeAscensos.FechaFutura, "La fecha del ascenso no puede ser posterior a hoy.", nameof(DatosDeAscenso.Fecha));

            await using var context = await _fabrica.CreateDbContextAsync();

            var bombero = await context.Bomberos
                .AsNoTracking()
                .IgnoreAutoIncludes()
                .SingleOrDefaultAsync(b => b.FichaId == datos.BomberoId);
            if (bombero is null)
                return Problema.ReglaDeNegocio(CodigosDeAscensos.BomberoInexistente, "El bombero elegido ya no existe.", nameof(DatosDeAscenso.BomberoId));

            // El grado se lee de la base: el de la pantalla puede ser de antes de otro ascenso.
            var gradoAnterior = bombero.Grado;
            if (!Enum.IsDefined(gradoAnterior))
                return Problema.ReglaDeNegocio(CodigosDeAscensos.GradoInvalido,
                    "El bombero tiene cargado un grado que no existe en el escalafón: no se puede calcular su ascenso.",
                    nameof(DatosDeAscenso.BomberoId));

            if (GradoSiguiente(gradoAnterior) is not { } gradoSiguiente)
                return Problema.ReglaDeNegocio(CodigosDeAscensos.GradoMaximo, "El bombero ya tiene el grado más alto.", nameof(DatosDeAscenso.BomberoId));

            if (datos.GradoNuevo != gradoSiguiente)
                return Problema.Conflicto(CodigosDeAscensos.GradoCambiado,
                    $"El grado del bombero cambió mientras tanto: ahora es {gradoAnterior.GetDisplayName()} y asciende a {gradoSiguiente.GetDisplayName()}.",
                    nameof(DatosDeAscenso.BomberoId));

            var ascenso = new AscensoBombero
            {
                BomberoId = bombero.FichaId,
                FechaAscenso = fecha,
                Descripcion = string.IsNullOrWhiteSpace(datos.Descripcion) ? null : datos.Descripcion.Trim(),
                GradoAntiguo = gradoAnterior,
                GradoAscenso = gradoSiguiente,
                NumeroLibero = datos.NumeroLibro!.Value,
                NumeroActa = datos.NumeroActa!.Value,
            };

            // El ascenso y el grado nuevo se guardan juntos. El grado se cambia solo si sigue
            // siendo el que se leyó: si otro ascenso lo cambió mientras tanto, no se guarda nada.
            await using var transaccion = await context.Database.BeginTransactionAsync();
            var actualizados = await context.Bomberos
                .IgnoreAutoIncludes()
                .Where(b => b.FichaId == bombero.FichaId && b.Grado == gradoAnterior)
                .ExecuteUpdateAsync(s => s.SetProperty(b => b.Grado, gradoSiguiente));
            if (actualizados == 0)
                return Problema.Conflicto(CodigosDeAscensos.GradoCambiado,
                    "El grado del bombero cambió mientras tanto.",
                    nameof(DatosDeAscenso.BomberoId));

            context.AscensoBomberos.Add(ascenso);
            await context.SaveChangesAsync();
            await transaccion.CommitAsync();

            var actor = await _usuarioActual.ObtenerAsync();
            _logger.LogInformation("El usuario {Actor} registró el ascenso {AscensoId} del bombero {BomberoId}: {GradoAnterior} a {GradoNuevo}.",
                actor?.UsuarioId, ascenso.AscensoBomberoId, bombero.FichaId, gradoAnterior, gradoSiguiente);

            return Resultado.ConValor(ascenso.AscensoBomberoId);
        }
    }
}
