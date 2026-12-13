using FireForce.Client.Services;
using FireForce.Core.Services.Comun;
using FireForce.Data;
using FireForce.Data.Models.Salidas.Componentes;
using FireForce.Data.Models.Salidas.Planillas;
using FireForce.Shared.DTOs.Salidas;
using FireForce.Shared.Enums;
using FireForce.Shared.Resultados;
using FireForce.Shared.Services;
using FireForce.Shared.Validacion;
using System.Text.RegularExpressions;
using FireForce.Data.Models.Salidas.Planillas.Incendios;
using Microsoft.EntityFrameworkCore;

namespace FireForce.Core.Services.Salidas
{
    /// <inheritdoc cref="ISalidaService"/>
    /// <remarks>
    /// El número de parte no tiene un índice único hasta la tanda de esquema: el servicio controla
    /// que no se repita dentro de su transacción, pero dos altas simultáneas con el mismo número
    /// todavía pueden pasar las dos.
    /// </remarks>
    public class SalidaService : ISalidaService
    {
        private readonly IDbContextFactory<BomberosDbContext> _fabrica;
        private readonly IUsuarioActual _usuarioActual;
        private readonly ILogger<SalidaService> _logger;

        public SalidaService(IDbContextFactory<BomberosDbContext> fabrica, IUsuarioActual usuarioActual, ILogger<SalidaService> logger)
        {
            _fabrica = fabrica;
            _usuarioActual = usuarioActual;
            _logger = logger;
        }

        public async Task<IReadOnlyList<SalidaParaLista>> ObtenerPorAnioAsync(int anio)
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            return await context.Salidas
                .AsNoTracking()
                .Where(s => s.AnioNumeroParte == anio)
                .OrderBy(s => s.NumeroParte)
                .Select(s => new SalidaParaLista
                {
                    Id = s.SalidaId,
                    NumeroParte = s.NumeroParte,
                    AnioNumeroParte = s.AnioNumeroParte,
                    TipoEmergencia = s.TipoEmergencia,
                    Descripcion = s.Descripcion,
                    Direccion = s.Direccion,
                    HoraSalida = s.HoraSalida,
                    Latitud = s.Latitud,
                    Longitud = s.Longitud
                })
                .ToListAsync();
        }

        public async Task<int> ObtenerProximoNumeroAsync(int anio)
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            return await UltimoNumeroAsync(context, anio) + 1;
        }

        public async Task<OpcionesDeSalida> ObtenerOpcionesAsync()
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            var bomberos = await context.Bomberos
                .AsNoTracking()
                .OrderBy(b => b.Usuario.Apellido).ThenBy(b => b.Usuario.Nombre)
                .Select(b => new BomberoParaSalida(b.FichaId, b.NumeroLegajo, b.Usuario.Nombre, b.Usuario.Apellido, b.Grado, b.Chofer))
                .ToListAsync();
            var moviles = await context.Moviles
                .AsNoTracking()
                .Where(m => m.Estado == TipoEstadoMovil.Activo)
                .OrderBy(m => m.NumeroMovil)
                .Select(m => new MovilParaSalida(m.VehiculoId, m.NumeroMovil, m.Kilometraje))
                .ToListAsync();
            var fuerzas = await context.Fuerzas
                .AsNoTracking()
                .OrderBy(f => f.NombreFuerza)
                .Select(f => new FuerzaParaSalida(f.Id, f.NombreFuerza))
                .ToListAsync();
            return new OpcionesDeSalida(bomberos, moviles, fuerzas);
        }

        public async Task<Resultado<DatosDeSalida>> ObtenerParaEditarAsync(int anio, int numeroParte)
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            var salida = await ConSusListas(context.Salidas)
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.NumeroParte == numeroParte && s.AnioNumeroParte == anio);
            if (salida is null)
                return NoEncontrada();
            return Resultado.ConValor(MapeoDeSalidas.ADatos(salida));
        }

        public async Task<Resultado<SalidaParaImprimir>> ObtenerParaImprimirAsync(int anio, int numeroParte)
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            var salida = await context.Salidas
                .AsNoTracking()
                .Include(s => s.Moviles).ThenInclude(m => m.Movil)
                .Include(s => s.Moviles).ThenInclude(m => m.Chofer)
                .Include(s => s.CuerpoParticipante).ThenInclude(c => c.Bombero)
                .Include(s => s.Damnificados)
                .Include(s => s.Seguro)
                .SingleOrDefaultAsync(s => s.NumeroParte == numeroParte && s.AnioNumeroParte == anio);
            if (salida is null)
                return NoEncontrada();

            var quienLleno = await context.Bomberos.AsNoTracking().SingleOrDefaultAsync(b => b.FichaId == salida.QuienLlenoId);
            var encargado = await context.Bomberos.AsNoTracking().SingleOrDefaultAsync(b => b.FichaId == salida.EncargadoId);
            var incendio = salida as Incendio;

            // La superficie se imprime solo si el detalle es un número, como antes.
            string? cantidadDeSuperficie = incendio is not null && int.TryParse(incendio.DetalleSuperficieAfectadaIncendio, out var superficie)
                ? superficie.ToString()
                : null;

            return Resultado.ConValor(new SalidaParaImprimir
            {
                NumeroParte = salida.NumeroParte,
                AnioSalida = salida.AnioNumeroParte,
                TipoSalida = Regex.Replace(salida.GetType().Name, "(?<!^)([A-Z])", " $1"),
                Fecha = salida.HoraSalida.Date,
                HoraSalida = salida.HoraSalida.ToString(@"HH\:mm\:ss"),
                HoraLlegada = salida.HoraLlegada.ToString(@"HH\:mm\:ss"),
                AvisadoPor = salida.NombreSolicitante + "," + salida.ApellidoSolicitante,
                NombreConfecciono = quienLleno?.Usuario.Nombre,
                ApellidoConfecciono = quienLleno?.Usuario.Apellido,
                ConfeccionoRango = quienLleno?.Grado.ToString(),
                GraduadoNombre = encargado?.Usuario.Nombre,
                GraduadoApellido = encargado?.Usuario.Apellido,
                GraduadoRango = quienLleno?.Grado.ToString(),
                Recepcionista = salida.NombreYApellidoReceptor ?? "No se registro recepcionista.",
                TipoServicio = "" + salida.TipoServicio,
                Direccion = salida.Direccion ?? "Dirección Desconocida",
                DetallesSalida = salida.Descripcion,
                SeguroCompania = salida.Seguro?.CompañiaAseguradora,
                Causa = incendio?.SuperficieAfectadaCausa,
                TipoAbertura = incendio?.TipoAbertura,
                TipoTecho = incendio?.TipoTecho,
                CantidadPisos = incendio?.CantidadPisos?.ToString(),
                CantidadPisosAfectados = incendio?.PisoAfectado?.ToString(),
                CantidadDeSuperficie = cantidadDeSuperficie,
                UnidadDeSuperficie = incendio?.TipoSuperficieAfectada.ToString(),
                Lugar = salida.GetType().GetProperty("TipoLugar") is { } tipoLugar ? "" + tipoLugar.GetValue(salida) : null,
                Zona = salida.TipoZona,
                Moviles = salida.Moviles
                    .Select(m => new MovilParaImprimir(m.MovilId, m.Movil?.NumeroMovil, m.KmLlegada, $"{m.Chofer?.Usuario.Apellido}, {m.Chofer?.Usuario.Nombre}"))
                    .ToList(),
                Bomberos = salida.CuerpoParticipante
                    .Select(c => new BomberoParaImprimir(c.Grado, c.Bombero?.Usuario.Apellido, c.Bombero?.Usuario.Nombre, c.MovilId))
                    .ToList(),
                Damnificados = salida.Damnificados
                    .Select(d => new DamnificadoParaImprimir(d.Apellido, d.Nombre, d.Documento, d.Sexo, d.Edad, d.Estado))
                    .ToList()
            });
        }

        public async Task<Resultado<NumeroDeParte>> AgregarAsync(DatosDeSalida datos)
        {
            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            Salida salida;
            try
            {
                salida = MapeoDeSalidas.AEntidad(datos);
            }
            catch (ArgumentException)
            {
                return TipoNoSoportado(datos);
            }
            salida.SalidaId = 0;
            if (ValidationHelper.ProblemaDeValidacion(salida) is { } entidadInvalida)
                return entidadInvalida;

            await using var context = await _fabrica.CreateDbContextAsync();
            await using var transaccion = await context.Database.BeginTransactionAsync();

            if (salida.AnioNumeroParte <= 0)
                salida.AnioNumeroParte = DateTime.Now.Year;
            if (salida.NumeroParte <= 0)
                salida.NumeroParte = await UltimoNumeroAsync(context, salida.AnioNumeroParte) + 1;

            if (await context.Salidas.AnyAsync(s => s.AnioNumeroParte == salida.AnioNumeroParte && s.NumeroParte == salida.NumeroParte))
                return Problema.Conflicto(CodigosDeSalidas.NumeroRepetido,
                    $"El número de parte {salida.NumeroParte}/{salida.AnioNumeroParte} ya existe.", nameof(DatosDeSalida.NumeroParte));

            if (await ReferenciaInexistenteAsync(context, salida) is { } inexistente)
                return inexistente;

            context.Salidas.Add(salida);
            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ErroresDeBase.EsReferenciaInexistente(ex))
            {
                await using var otro = await _fabrica.CreateDbContextAsync();
                return await ReferenciaInexistenteAsync(otro, salida) ?? throw ex;
            }
            await transaccion.CommitAsync();

            await RegistrarAutoriaAsync("cargó", salida);
            return Resultado.ConValor(new NumeroDeParte(salida.AnioNumeroParte, salida.NumeroParte));
        }

        public async Task<Resultado<NumeroDeParte>> EditarAsync(int salidaId, DatosDeSalida datos)
        {
            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            Salida nueva;
            try
            {
                nueva = MapeoDeSalidas.AEntidad(datos);
            }
            catch (ArgumentException)
            {
                return TipoNoSoportado(datos);
            }

            await using var context = await _fabrica.CreateDbContextAsync();
            await using var transaccion = await context.Database.BeginTransactionAsync();

            var existente = await ConSusListas(context.Salidas)
                .AsTracking()
                .FirstOrDefaultAsync(s => s.SalidaId == salidaId);
            if (existente is null)
                return NoEncontrada();
            if (existente.GetType() != nueva.GetType())
                return Problema.Conflicto(CodigosDeSalidas.TipoCambiado,
                    "Los datos no son del tipo de emergencia de la salida: volvé a abrirla.");

            // El número, el año y el tipo de una salida no cambian al editarla.
            nueva.SalidaId = existente.SalidaId;
            nueva.NumeroParte = existente.NumeroParte;
            nueva.AnioNumeroParte = existente.AnioNumeroParte;
            nueva.TipoEmergencia = existente.TipoEmergencia;
            if (ValidationHelper.ProblemaDeValidacion(nueva) is { } entidadInvalida)
                return entidadInvalida;
            if (await ReferenciaInexistenteAsync(context, nueva) is { } inexistente)
                return inexistente;

            context.Entry(existente).CurrentValues.SetValues(nueva);

            Sincronizar(context, existente.CuerpoParticipante, nueva.CuerpoParticipante, b => b.BomberoSalidaId, (fila, dato) =>
            {
                fila.BomberoId = dato.BomberoId;
                fila.Grado = dato.Grado;
                fila.MovilId = dato.MovilId;
            });
            Sincronizar(context, existente.Moviles, nueva.Moviles, m => m.MovilSalidaId, (fila, dato) =>
            {
                fila.ChoferId = dato.ChoferId;
                fila.MovilId = dato.MovilId;
                fila.KmLlegada = dato.KmLlegada;
            });
            Sincronizar(context, existente.FuerzasIntervinientes, nueva.FuerzasIntervinientes, f => f.Id, (fila, dato) =>
            {
                fila.EncargadoApellidoyNombre = dato.EncargadoApellidoyNombre;
                fila.NumeroUnidad = dato.NumeroUnidad;
                fila.FuerzaIntervinienteId = dato.FuerzaIntervinienteId;
            });

            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return NoEncontrada();
            }
            catch (DbUpdateException ex) when (ErroresDeBase.EsReferenciaInexistente(ex))
            {
                await using var otro = await _fabrica.CreateDbContextAsync();
                return await ReferenciaInexistenteAsync(otro, nueva) ?? throw ex;
            }
            await transaccion.CommitAsync();

            await RegistrarAutoriaAsync("editó", existente);
            return Resultado.ConValor(new NumeroDeParte(existente.AnioNumeroParte, existente.NumeroParte));
        }

        /// <summary>
        /// Deja en la lista de la base las filas que llegaron: borra las que faltan, actualiza las
        /// que tienen id y agrega las nuevas (id 0).
        /// </summary>
        private static void Sincronizar<T>(BomberosDbContext context, List<T> enLaBase, List<T> recibidas, Func<T, int> id, Action<T, T> actualizar)
            where T : class
        {
            var idsRecibidos = recibidas.Select(id).Where(i => i != 0).ToHashSet();
            foreach (var fila in enLaBase.Where(f => !idsRecibidos.Contains(id(f))).ToList())
                context.Remove(fila);

            foreach (var recibida in recibidas)
            {
                var fila = id(recibida) == 0 ? null : enLaBase.FirstOrDefault(f => id(f) == id(recibida));
                if (fila is null)
                    enLaBase.Add(recibida);
                else
                    actualizar(fila, recibida);
            }
        }

        private static IQueryable<Salida> ConSusListas(IQueryable<Salida> salidas) => salidas
            .Include(s => s.Moviles).ThenInclude(m => m.Chofer)
            .Include(s => s.Moviles).ThenInclude(m => m.Movil)
            .Include(s => s.CuerpoParticipante).ThenInclude(c => c.Bombero)
            .Include(s => s.CuerpoParticipante).ThenInclude(c => c.MovilAsignado)
            .Include(s => s.FuerzasIntervinientes).ThenInclude(f => f.Fuerzainterviniente);

        private static Task<int> UltimoNumeroAsync(BomberosDbContext context, int anio) => context.Salidas
            .Where(s => s.AnioNumeroParte == anio)
            .MaxAsync(s => (int?)s.NumeroParte)
            .ContinueWith(t => t.Result ?? 0);

        /// <summary>Lo que la salida nombra y no existe en la base (un bombero, un móvil, una fuerza), o <c>null</c>.</summary>
        private static async Task<Problema?> ReferenciaInexistenteAsync(BomberosDbContext context, Salida salida)
        {
            var bomberos = new[] { salida.EncargadoId, salida.QuienLlenoId }
                .Concat(salida.Moviles.Select(m => m.ChoferId))
                .Concat(salida.CuerpoParticipante.Select(c => c.BomberoId))
                .Distinct()
                .ToList();
            var existentes = await context.Bomberos.Where(b => bomberos.Contains(b.FichaId)).Select(b => b.FichaId).ToListAsync();
            if (bomberos.Except(existentes).Any())
            {
                var campo = !existentes.Contains(salida.EncargadoId) ? nameof(DatosDeSalida.BomberoEncargadoId)
                    : !existentes.Contains(salida.QuienLlenoId) ? nameof(DatosDeSalida.BomberoPlanillaId)
                    : null;
                return Problema.ReglaDeNegocio(CodigosDeSalidas.BomberoInexistente,
                    "Uno de los bomberos elegidos ya no existe: volvé a elegirlo.", campo);
            }

            var moviles = salida.Moviles.Select(m => m.MovilId)
                .Concat(salida.CuerpoParticipante.Where(c => c.MovilId.HasValue).Select(c => c.MovilId!.Value))
                .Distinct()
                .ToList();
            var movilesExistentes = await context.Moviles.CountAsync(m => moviles.Contains(m.VehiculoId));
            if (movilesExistentes != moviles.Count)
                return Problema.ReglaDeNegocio(CodigosDeSalidas.MovilInexistente,
                    "Uno de los móviles elegidos ya no existe: volvé a elegirlo.");

            var fuerzas = salida.FuerzasIntervinientes.Select(f => f.FuerzaIntervinienteId).Distinct().ToList();
            var fuerzasExistentes = await context.Fuerzas.CountAsync(f => fuerzas.Contains(f.Id));
            if (fuerzasExistentes != fuerzas.Count)
                return Problema.ReglaDeNegocio(CodigosDeSalidas.FuerzaInexistente,
                    "Una de las fuerzas intervinientes elegidas ya no existe: volvé a elegirla.");

            return null;
        }

        private static Problema NoEncontrada() =>
            Problema.NoEncontrado(CodigosDeSalidas.NoEncontrada, "No se encontró la salida.");

        private static Problema TipoNoSoportado(DatosDeSalida datos) =>
            Problema.ReglaDeNegocio(CodigosDeSalidas.TipoNoSoportado,
                $"El tipo de emergencia {datos.TipoEmergencia} no tiene formulario de carga.");

        private async Task RegistrarAutoriaAsync(string accion, Salida salida)
        {
            var cuenta = await _usuarioActual.ObtenerAsync();
            _logger.LogInformation("{Usuario} {Accion} la salida {Numero}/{Anio} (id {Id})",
                cuenta?.UsuarioId, accion, salida.NumeroParte, salida.AnioNumeroParte, salida.SalidaId);
        }
    }
}
