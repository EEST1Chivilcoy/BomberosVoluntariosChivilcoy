using FireForce.Core.Services.Comun;
using FireForce.Data;
using FireForce.Data.Models.Personas;
using FireForce.Data.Models.Salidas.Componentes;
using FireForce.Data.Models.Salidas.Planillas;
using FireForce.Shared.DTOs.Salidas;
using FireForce.Shared.Enums;
using FireForce.Shared.Enums.Salidas;
using FireForce.Shared.Resultados;
using FireForce.Shared.Services;
using FireForce.Shared.Validacion;
using System.Text.RegularExpressions;
using FireForce.Data.Models.Salidas.Planillas.Incendios;
using FireForce.Data.Models.Salidas.Planillas.Servicios;
using Microsoft.EntityFrameworkCore;

namespace FireForce.Core.Services.Salidas
{
    /// <inheritdoc cref="ISalidaService"/>
    /// <remarks>
    /// El número de parte es único por año: el servicio lo controla dentro de su transacción y el
    /// índice único de la base rechaza lo que se escape entre dos altas simultáneas.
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
                .Select(m => new MovilParaSalida(m.VehiculoId, m.NumeroMovil ?? "", m.Kilometraje))
                .ToListAsync();
            var fuerzas = await context.Fuerzas
                .AsNoTracking()
                .OrderBy(f => f.NombreFuerza)
                .Select(f => new FuerzaParaSalida(f.Id, f.NombreFuerza ?? "Sin Nombre"))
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
                .AsSplitQuery()
                .Include(s => s.Moviles).ThenInclude(m => m.Movil)
                .Include(s => s.Moviles).ThenInclude(m => m.Chofer)
                .Include(s => s.CuerpoParticipante).ThenInclude(c => c.Bombero)
                .Include(s => s.Damnificados)
                .Include(s => s.Seguro)
                .FirstOrDefaultAsync(s => s.NumeroParte == numeroParte && s.AnioNumeroParte == anio);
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
                AvisadoPor = string.IsNullOrWhiteSpace(salida.NombreSolicitante) && string.IsNullOrWhiteSpace(salida.ApellidoSolicitante)
                    ? "No se registró solicitante."
                    : salida.NombreSolicitante + "," + salida.ApellidoSolicitante,
                NombreConfecciono = quienLleno?.Usuario.Nombre,
                ApellidoConfecciono = quienLleno?.Usuario.Apellido,
                ConfeccionoRango = quienLleno?.Grado.ToString(),
                GraduadoNombre = encargado?.Usuario.Nombre,
                GraduadoApellido = encargado?.Usuario.Apellido,
                GraduadoRango = encargado?.Grado.ToString(),
                Recepcionista = string.IsNullOrWhiteSpace(salida.NombreYApellidoReceptor?.Trim(' ', ',')) ? "No se registro recepcionista." : salida.NombreYApellidoReceptor,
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
            if (DatosInvalidos(datos) is { } invalido)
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

            if (salida.AnioNumeroParte <= 0)
                salida.AnioNumeroParte = DateTime.Now.Year;

            await using var context = await _fabrica.CreateDbContextAsync();
            await using var transaccion = await context.Database.BeginTransactionAsync();

            // Las altas de un mismo año se hacen de a una: bloquear las salidas del año hace esperar a
            // la otra, que después ve el número tomado. El índice único cubre lo que se escape.
            await context.Database
                .SqlQuery<int>($"SELECT SalidaId AS Value FROM Salidas WHERE AnioNumeroParte = {salida.AnioNumeroParte} FOR UPDATE")
                .ToListAsync();
            var numeroAutomatico = salida.NumeroParte <= 0;
            if (numeroAutomatico)
                salida.NumeroParte = await UltimoNumeroAsync(context, salida.AnioNumeroParte) + 1;

            if (await context.Salidas.AnyAsync(s => s.AnioNumeroParte == salida.AnioNumeroParte && s.NumeroParte == salida.NumeroParte))
                return Problema.Conflicto(CodigosDeSalidas.NumeroRepetido,
                    $"El número de parte {salida.NumeroParte}/{salida.AnioNumeroParte} ya existe.", nameof(DatosDeSalida.NumeroParte));

            if (await ReferenciaInexistenteAsync(context, salida) is { } inexistente)
                return inexistente;
            await CompletarReceptorAsync(context, datos, salida);

            context.Salidas.Add(salida);
            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ErroresDeBase.EsReferenciaInexistente(ex))
            {
                await using var otro = await _fabrica.CreateDbContextAsync();
                if (await ReferenciaInexistenteAsync(otro, salida) is { } problema)
                    return problema;
                throw;
            }
            catch (Exception ex) when (ErroresDeBase.EsValorRepetido(ex) || ErroresDeBase.EsBloqueoMutuo(ex))
            {
                // Otra alta tomó el mismo número al mismo tiempo. Si el número lo puso el sistema, la
                // persona no eligió nada: vuelve a guardar y le toca el siguiente.
                return numeroAutomatico
                    ? Problema.Conflicto(CodigosDeSalidas.NumeroRepetido,
                        "Otra persona guardó una salida al mismo tiempo. Volvé a guardar: le toca el número siguiente.")
                    : Problema.Conflicto(CodigosDeSalidas.NumeroRepetido,
                        $"El número de parte {salida.NumeroParte}/{salida.AnioNumeroParte} ya existe.", nameof(DatosDeSalida.NumeroParte));
            }
            await transaccion.CommitAsync();

            await RegistrarAutoriaAsync("cargó", salida);
            return Resultado.ConValor(new NumeroDeParte(salida.AnioNumeroParte, salida.NumeroParte));
        }

        public async Task<Resultado<NumeroDeParte>> EditarAsync(int salidaId, DatosDeSalida datos)
        {
            if (DatosInvalidos(datos) is { } invalido)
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

            // Dos ediciones de la misma salida se hacen de a una.
            await context.Database
                .SqlQuery<int>($"SELECT SalidaId AS Value FROM Salidas WHERE SalidaId = {salidaId} FOR UPDATE")
                .ToListAsync();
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
            if (await ReferenciaInexistenteAsync(context, nueva) is { } inexistente)
                return inexistente;
            if (FilaQueYaNoEsta(existente, nueva) is { } cambiada)
                return cambiada;
            await CompletarReceptorAsync(context, datos, nueva);

            // Las columnas que el formulario no carga (el seguro, los "otro" de cada tipo) conservan
            // lo que ya tenían: SetValues las pisaría con vacío.
            var entrada = context.Entry(existente);
            entrada.CurrentValues.SetValues(nueva);
            foreach (var columna in ColumnasQueElFormularioNoCarga(existente))
                entrada.Property(columna).CurrentValue = entrada.Property(columna).OriginalValue;
            if (ValidationHelper.ProblemaDeValidacion(existente) is { } entidadInvalida)
                return entidadInvalida;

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
                fila.CargoCombustible = dato.CargoCombustible;
                fila.NumeroFactura = dato.NumeroFactura;
                fila.FechaFactura = dato.FechaFactura;
                fila.TipoCombustible = dato.TipoCombustible;
                fila.CantidadLitros = dato.CantidadLitros;
                fila.QuienLleno = dato.QuienLleno;
                fila.TelefonoQuienLleno = dato.TelefonoQuienLleno;
            });
            Sincronizar(context, existente.FuerzasIntervinientes, nueva.FuerzasIntervinientes, f => f.Id, (fila, dato) =>
            {
                fila.EncargadoApellidoYNombre = dato.EncargadoApellidoYNombre;
                fila.NumeroUnidad = dato.NumeroUnidad;
                fila.FuerzaIntervinienteId = dato.FuerzaIntervinienteId;
            });

            // Un damnificado de una fuerza que ya estaba apunta a la fila de la base; uno de una
            // fuerza nueva, a la fila que se acaba de agregar.
            foreach (var damnificado in nueva.Damnificados)
            {
                if (damnificado.FuerzaInterviniente is { Id: not 0 } fuerza)
                {
                    damnificado.FuerzaIntervinienteId = fuerza.Id;
                    damnificado.FuerzaInterviniente = null;
                }
            }
            Sincronizar(context, existente.Damnificados, nueva.Damnificados, d => d.DamnificadoSalidaId, (fila, dato) =>
            {
                fila.Nombre = dato.Nombre;
                fila.Apellido = dato.Apellido;
                fila.Documento = dato.Documento;
                fila.Sexo = dato.Sexo;
                fila.LugarNacimiento = dato.LugarNacimiento;
                fila.Edad = dato.Edad;
                fila.Estado = dato.Estado;
                fila.Destino = dato.Destino;
                // La navegación y la clave tienen que coincidir: EF ya enlazó la fila con su fuerza.
                fila.FuerzaInterviniente = dato.FuerzaInterviniente
                    ?? existente.FuerzasIntervinientes.FirstOrDefault(f => f.Id == dato.FuerzaIntervinienteId && context.Entry(f).State != EntityState.Deleted);
                fila.FuerzaIntervinienteId = fila.FuerzaInterviniente is { Id: not 0 } enlazada ? enlazada.Id : null;
            });
            SincronizarVehiculos(context, existente, nueva);

            Sincronizar(context, existente.Animales, nueva.Animales, a => a.AnimalSalidaId, (fila, dato) =>
            {
                fila.Tipo = dato.Tipo;
                fila.TipoOtro = dato.TipoOtro;
                fila.Estado = dato.Estado;
                fila.Cantidad = dato.Cantidad;
                fila.Nombre = dato.Nombre;
                fila.Observaciones = dato.Observaciones;
                fila.NombreResponsable = dato.NombreResponsable;
                fila.ApellidoResponsable = dato.ApellidoResponsable;
                fila.DocumentoResponsable = dato.DocumentoResponsable;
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
                if (await ReferenciaInexistenteAsync(otro, nueva) is { } problema)
                    return problema;
                throw;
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

        /// <summary>
        /// Sincroniza los vehículos afectados y sus ocupantes. Va después de los damnificados: un
        /// ocupante apunta a la fila de su damnificado, que puede ser nueva.
        /// </summary>
        /// <remarks>
        /// Un ocupante es único por damnificado, así que no se borra y se vuelve a crear: el que ya
        /// estaba se mueve de vehículo o cambia de rol. Los vehículos que se quitan se borran al
        /// final, cuando ya no tienen a los ocupantes que pasaron a otro.
        /// </remarks>
        private static void SincronizarVehiculos(BomberosDbContext context, Salida existente, Salida nueva)
        {
            // Lo que pide el formulario, con las filas de la base: el vehículo, el damnificado y el rol.
            DamnificadoSalida FilaDelDamnificado(DamnificadoSalida dato) => dato.DamnificadoSalidaId == 0
                ? dato
                : existente.Damnificados.First(d => d.DamnificadoSalidaId == dato.DamnificadoSalidaId);

            var pedidos = new List<(VehiculoAfectado Vehiculo, DamnificadoSalida Damnificado, TipoOcupante Rol)>();
            foreach (var dato in nueva.VehiculosAfectados)
            {
                var ocupantes = dato.Ocupantes.ToList();
                dato.Ocupantes.Clear();

                var fila = dato.VehiculoId == 0 ? null : existente.VehiculosAfectados.FirstOrDefault(v => v.VehiculoId == dato.VehiculoId);
                if (fila is null)
                {
                    dato.VehiculoId = 0;
                    existente.VehiculosAfectados.Add(dato);
                    fila = dato;
                }
                else
                {
                    fila.Marca = dato.Marca;
                    fila.Modelo = dato.Modelo;
                    fila.Año = dato.Año;
                    fila.Patente = dato.Patente;
                    fila.Tipo = dato.Tipo;
                    fila.Color = dato.Color;
                    fila.Airbag = dato.Airbag;
                    fila.Observaciones = dato.Observaciones;
                    fila.SeConoceConductor = dato.SeConoceConductor;
                    fila.NombreYApellidoDuenio = dato.NombreYApellidoDuenio;
                    if (dato.Seguro is null)
                    {
                        if (fila.Seguro is { } sobrante)
                            context.Remove(sobrante);
                        fila.Seguro = null;
                    }
                    else if (fila.Seguro is null)
                        fila.Seguro = dato.Seguro;
                    else
                    {
                        fila.Seguro.CompañiaAseguradora = dato.Seguro.CompañiaAseguradora;
                        fila.Seguro.NumeroDePoliza = dato.Seguro.NumeroDePoliza;
                        fila.Seguro.FechaDeVencimiento = dato.Seguro.FechaDeVencimiento;
                    }
                }

                foreach (var ocupante in ocupantes)
                    pedidos.Add((fila, FilaDelDamnificado(ocupante.Damnificado), ocupante.Rol));
            }

            // Los ocupantes que ya estaban: siguen (quizás en otro vehículo o con otro rol) o se van.
            // Uno cuyo damnificado se quitó ya quedó marcado para borrar con él.
            var enLaBase = existente.VehiculosAfectados
                .SelectMany(v => v.Ocupantes)
                .Where(o => o.OcupanteVehiculoId != 0 && context.Entry(o).State != EntityState.Deleted)
                .ToList();
            foreach (var ocupante in enLaBase)
            {
                var pedido = pedidos.FirstOrDefault(p => p.Damnificado.DamnificadoSalidaId == ocupante.DamnificadoSalidaId && ocupante.DamnificadoSalidaId != 0);
                if (pedido.Vehiculo is null)
                {
                    context.Remove(ocupante);
                    continue;
                }
                if (!ReferenceEquals(ocupante.VehiculoAfectado, pedido.Vehiculo))
                {
                    ocupante.VehiculoAfectado.Ocupantes.Remove(ocupante);
                    pedido.Vehiculo.Ocupantes.Add(ocupante);
                    ocupante.VehiculoAfectado = pedido.Vehiculo;
                }
                ocupante.Rol = pedido.Rol;
                pedidos.Remove(pedido);
            }
            foreach (var (vehiculo, damnificado, rol) in pedidos)
                vehiculo.Ocupantes.Add(new OcupanteVehiculo { Damnificado = damnificado, Rol = rol });

            // Por último, los vehículos que ya no vienen, con lo que les quedó.
            context.ChangeTracker.DetectChanges();
            var recibidos = nueva.VehiculosAfectados.Select(v => v.VehiculoId).Where(id => id != 0).ToHashSet();
            foreach (var vehiculo in existente.VehiculosAfectados.Where(v => v.VehiculoId != 0 && !recibidos.Contains(v.VehiculoId)).ToList())
            {
                if (vehiculo.Seguro is { } seguro)
                    context.Remove(seguro);
                context.Remove(vehiculo);
            }
        }

        private static IQueryable<Salida> ConSusListas(IQueryable<Salida> salidas) => salidas
            .AsSplitQuery()
            .Include(s => s.Moviles).ThenInclude(m => m.Chofer)
            .Include(s => s.Moviles).ThenInclude(m => m.Movil)
            .Include(s => s.CuerpoParticipante).ThenInclude(c => c.Bombero)
            .Include(s => s.CuerpoParticipante).ThenInclude(c => c.MovilAsignado)
            .Include(s => s.FuerzasIntervinientes).ThenInclude(f => f.Fuerzainterviniente)
            .Include(s => s.Damnificados)
            .Include(s => s.VehiculosAfectados).ThenInclude(v => v.Ocupantes)
            .Include(s => s.VehiculosAfectados).ThenInclude(v => v.Seguro)
            .Include(s => s.Animales);

        private static async Task<int> UltimoNumeroAsync(BomberosDbContext context, int anio) =>
            await context.Salidas
                .Where(s => s.AnioNumeroParte == anio)
                .MaxAsync(s => (int?)s.NumeroParte) ?? 0;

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

        /// <summary>
        /// Las columnas de cada tipo de salida que el formulario no muestra ni el mapeo escribe. Al
        /// editar se conservan.
        /// </summary>
        private static IEnumerable<string> ColumnasQueElFormularioNoCarga(Salida salida)
        {
            yield return nameof(Salida.SeguroId);
            switch (salida)
            {
                case FireForce.Data.Models.Salidas.Planillas.Accidente:
                    yield return nameof(FireForce.Data.Models.Salidas.Planillas.Accidente.OtroCondicion);
                    break;
                case Incendio:
                    yield return nameof(Incendio.OtroLugarIncendio);
                    break;
                case FireForce.Data.Models.Salidas.Planillas.Rescate:
                    yield return nameof(FireForce.Data.Models.Salidas.Planillas.Rescate.OtroLugarRescate);
                    break;
            }
            if (salida is ServicioEspecial and not (ServicioEspecialRepresentacion or ServicioEspecialPrevencion))
                yield return nameof(ServicioEspecial.TipoOrganizacion);
            switch (salida)
            {
                case ServicioEspecialColocacionDriza:
                    yield return nameof(ServicioEspecialColocacionDriza.TipoLugar);
                    break;
                case ServicioEspecialFalsaAlarma:
                    yield return nameof(ServicioEspecialFalsaAlarma.Detalles);
                    break;
                case ServicioEspecialRetiradoDeObito:
                    yield return nameof(ServicioEspecialRetiradoDeObito.DetallesObito);
                    break;
                case ServicioEspecialSuministroAgua:
                    yield return nameof(ServicioEspecialSuministroAgua.DetallesSuministroAgua);
                    yield return nameof(ServicioEspecialSuministroAgua.NombreEstablecimientoSuministroAgua);
                    break;
            }
        }

        /// <summary>
        /// Una fila con id que ya no está en la salida (otra persona la quitó mientras tanto): no
        /// se vuelve a insertar con ese id, se pide recargar.
        /// </summary>
        private static Problema? FilaQueYaNoEsta(Salida existente, Salida nueva)
        {
            bool Falta<T>(IEnumerable<T> recibidas, IEnumerable<T> enLaBase, Func<T, int> id) =>
                recibidas.Select(id).Where(i => i != 0).Except(enLaBase.Select(id)).Any();

            if (Falta(nueva.Moviles, existente.Moviles, m => m.MovilSalidaId)
                || Falta(nueva.CuerpoParticipante, existente.CuerpoParticipante, b => b.BomberoSalidaId)
                || Falta(nueva.FuerzasIntervinientes, existente.FuerzasIntervinientes, f => f.Id)
                || Falta(nueva.Damnificados, existente.Damnificados, d => d.DamnificadoSalidaId)
                || Falta(nueva.VehiculosAfectados, existente.VehiculosAfectados, v => v.VehiculoId)
                || Falta(nueva.Animales, existente.Animales, a => a.AnimalSalidaId))
                return Problema.Conflicto(CodigosDeSalidas.SalidaCambiada,
                    "La salida cambió mientras la editabas: volvé a abrirla para ver los cambios.");
            return null;
        }

        /// <summary>
        /// Valida el DTO y cada elemento de sus listas, y que la salida no repita un bombero, un
        /// móvil, un chofer ni la unidad de una fuerza, y que el móvil de cada bombero haya salido.
        /// </summary>
        private static Problema? DatosInvalidos(DatosDeSalida datos)
        {
            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            IEnumerable<(string Lista, object Elemento)> elementos =
                datos.Moviles.Select(m => (nameof(DatosDeSalida.Moviles), (object)m))
                .Concat(datos.CuerpoParticipante.Select(b => (nameof(DatosDeSalida.CuerpoParticipante), (object)b)))
                .Concat(datos.FuerzasIntervinientes.Select(f => (nameof(DatosDeSalida.FuerzasIntervinientes), (object)f)))
                .Concat(datos.Damnificados.Select(d => (nameof(DatosDeSalida.Damnificados), (object)d)))
                .Concat(datos.AnimalesDamnificados.Select(a => (nameof(DatosDeSalida.AnimalesDamnificados), (object)a)))
                .Concat(datos.VehiculosDamnificados.Select(v => (nameof(DatosDeSalida.VehiculosDamnificados), (object)v)))
                .Concat(datos.Departamentos.Select(d => (nameof(DatosDeSalida.Departamentos), (object)d)));
            foreach (var (lista, elemento) in elementos)
            {
                if (ValidationHelper.ProblemaDeValidacion(elemento) is { Errores: { } errores })
                    return Error(lista, errores.SelectMany(e => e.Value).First());
            }

            if (Repetido(datos.CuerpoParticipante.Select(b => b.BomberoId)))
                return Error(nameof(DatosDeSalida.CuerpoParticipante), "Un bombero figura dos veces en el cuerpo participante.");
            if (Repetido(datos.Moviles.Select(m => m.MovilId)))
                return Error(nameof(DatosDeSalida.Moviles), "Un móvil figura dos veces en la salida.");
            if (Repetido(datos.Moviles.Select(m => m.ChoferId)))
                return Error(nameof(DatosDeSalida.Moviles), "Un chofer figura en dos móviles.");
            if (Repetido(datos.FuerzasIntervinientes.Select(f => $"{f.FuerzaIntervinienteId}|{f.NumeroUnidad?.Trim().ToUpperInvariant()}")))
                return Error(nameof(DatosDeSalida.FuerzasIntervinientes), "Una unidad de una fuerza figura dos veces.");
            // Cada ocupante de un vehículo es un damnificado de la salida, y va en un solo vehículo.
            if (Repetido(datos.Damnificados.Select(d => d.Id).Where(id => id != 0)))
                return Error(nameof(DatosDeSalida.Damnificados), "Un damnificado figura dos veces.");
            if (Repetido(datos.VehiculosDamnificados.Select(v => v.Id).Where(id => id != 0)))
                return Error(nameof(DatosDeSalida.VehiculosDamnificados), "Un vehículo figura dos veces.");
            var ocupantes = datos.VehiculosDamnificados
                .SelectMany(v => v.Pasajeros.Prepend(v.SeConoceConductor ? v.Conductor : null).OfType<DamnificadoEnSalida>())
                .Select(d => MapeoDeSalidas.IndiceDelDamnificado(datos, d))
                .ToList();
            if (ocupantes.Any(i => i < 0))
                return Error(nameof(DatosDeSalida.VehiculosDamnificados), "Un ocupante de un vehículo no figura entre los damnificados.");
            if (Repetido(ocupantes))
                return Error(nameof(DatosDeSalida.VehiculosDamnificados), "Un damnificado figura dos veces entre los ocupantes de los vehículos.");

            var moviles = datos.Moviles.Select(m => m.MovilId).ToHashSet();
            if (datos.CuerpoParticipante.Any(b => b.MovilId is int movil && !moviles.Contains(movil)))
                return Error(nameof(DatosDeSalida.CuerpoParticipante), "Un bombero está asignado a un móvil que no figura en la salida.");

            return DocumentoInvalido(datos);

            static bool Repetido<T>(IEnumerable<T> valores) => valores.GroupBy(v => v).Any(g => g.Count() > 1);
            static Problema Error(string campo, string mensaje) =>
                Problema.Validacion(new Dictionary<string, string[]> { [campo] = new[] { mensaje } });
        }

        /// <summary>El documento de un damnificado se guarda como número: tiene que serlo.</summary>
        private static Problema? DocumentoInvalido(DatosDeSalida datos)
        {
            var invalido = datos.Damnificados.FirstOrDefault(d => !string.IsNullOrWhiteSpace(d.Dni) && !int.TryParse(d.Dni.Trim(), out _));
            return invalido is null ? null : Problema.Validacion(new Dictionary<string, string[]>
            {
                [nameof(DatosDeSalida.Damnificados)] = new[] { $"El documento del damnificado {invalido.NombreYApellido} tiene que ser un número." }
            });
        }

        /// <summary>Si el receptor fue un bombero, se guarda su apellido y nombre.</summary>
        private static async Task CompletarReceptorAsync(BomberosDbContext context, DatosDeSalida datos, Salida salida)
        {
            if (datos.TipoReceptoria != TipoReceptoria.Bombero)
                return;
            // Con un bombero receptor, los nombres tipeados no cuentan: vale el bombero, o nada.
            salida.NombreYApellidoReceptor = datos.BomberoReceptor is int bomberoId
                ? await context.Bomberos
                    .Where(b => b.FichaId == bomberoId)
                    .Select(b => b.Usuario.Apellido + ", " + b.Usuario.Nombre)
                    .FirstOrDefaultAsync()
                : null;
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
