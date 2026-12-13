using System.Text.RegularExpressions;
using FireForce.Client.Services;
using FireForce.Core.Services.Comun;
using FireForce.Data;
using FireForce.Data.Models.Imagenes;
using FireForce.Data.Models.Vehiculos.Flota;
using FireForce.Shared.DTOs.Vehiculos;
using FireForce.Shared.Enums;
using FireForce.Shared.Enums.Discriminadores;
using FireForce.Shared.Resultados;
using FireForce.Shared.Services;
using FireForce.Shared.Validacion;
using Microsoft.EntityFrameworkCore;

namespace FireForce.Core.Services.Vehiculos
{
    /// <inheritdoc cref="IVehiculoService"/>
    public class VehiculoService : IVehiculoService
    {
        private readonly IDbContextFactory<BomberosDbContext> _fabrica;
        private readonly IUsuarioActual _usuarioActual;
        private readonly ILogger<VehiculoService> _logger;

        public VehiculoService(IDbContextFactory<BomberosDbContext> fabrica, IUsuarioActual usuarioActual, ILogger<VehiculoService> logger)
        {
            _fabrica = fabrica;
            _usuarioActual = usuarioActual;
            _logger = logger;
        }

        public async Task<IReadOnlyList<VehiculoParaLista>> ObtenerPorEstadoAsync(TipoEstadoMovil estado)
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            var unidades = await context.VehiculoSalidas
                .AsNoTracking()
                .Where(v => v.Estado == estado)
                .Select(v => new VehiculoParaLista(
                    v.VehiculoId,
                    v.NumeroMovil ?? "-",
                    v.Estado,
                    v.Discriminador == TipoVehiculo.Embarcacion,
                    v.ImagenId))
                .ToListAsync();

            // Primero los números de solo dígitos, en orden numérico ("2" antes que "10"); después
            // los demás, por el primer número que tengan.
            return unidades
                .OrderBy(v => Regex.IsMatch(v.NumeroMovil, @"^\d+$") ? 0 : 1)
                .ThenBy(v => PrimerNumero(v.NumeroMovil))
                .ThenBy(v => v.NumeroMovil, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        public async Task<Resultado<VehiculoDetalle>> ObtenerDetalleAsync(int id)
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            var vehiculo = await context.VehiculoSalidas
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.VehiculoId == id);
            if (vehiculo is null)
                return NoEncontrado();

            string? encargado = null;
            if (vehiculo.EncargadoId is int encargadoId)
            {
                encargado = await context.Bomberos
                    .AsNoTracking()
                    .Where(b => b.FichaId == encargadoId)
                    .Select(b => b.Usuario.Apellido + ", " + b.Usuario.Nombre)
                    .FirstOrDefaultAsync();
            }

            return Resultado.ConValor(new VehiculoDetalle(id, ADatos(vehiculo), encargado, vehiculo.ImagenId));
        }

        public async Task<Resultado<VehiculoParaEditar>> ObtenerParaEditarAsync(int id)
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            var vehiculo = await context.VehiculoSalidas
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.VehiculoId == id);

            return vehiculo is null
                ? NoEncontrado()
                : Resultado.ConValor(new VehiculoParaEditar(ADatos(vehiculo), vehiculo.ImagenId));
        }

        public async Task<Resultado<int>> AgregarAsync(DatosDeVehiculo datos, FotoDeVehiculo? foto)
        {
            ArgumentNullException.ThrowIfNull(datos);

            datos = datos.ParaGuardar();
            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;
            if (foto is null)
                return SinFoto();
            if (ValidationHelper.ProblemaDeValidacion(foto) is { } fotoInvalida)
                return fotoInvalida;

            await using var context = await _fabrica.CreateDbContextAsync();
            await using var transaccion = await context.Database.BeginTransactionAsync();

            var numero = datos.NumeroMovil!.Trim();
            if (await ExisteOtroConElNumeroAsync(context, numero, idExcluido: null))
                return NumeroRepetido(numero);
            if (await EncargadoInexistenteAsync(context, datos.EncargadoId))
                return EncargadoInexistente();

            VehiculoSalida vehiculo = datos.EsEmbarcacion ? new Embarcacion() : new Movil();
            Volcar(vehiculo, datos, numero);
            context.VehiculoSalidas.Add(vehiculo);
            if (await GuardarAsync(context, numero) is { } problema)
                return problema;

            await GuardarFotoAsync(context, vehiculo, foto);

            await transaccion.CommitAsync();
            await RegistrarAutoriaAsync("dio de alta", vehiculo.VehiculoId);
            return Resultado.ConValor(vehiculo.VehiculoId);
        }

        public async Task<Resultado> EditarAsync(int id, DatosDeVehiculo datos, FotoDeVehiculo? foto)
        {
            ArgumentNullException.ThrowIfNull(datos);

            datos = datos.ParaGuardar();
            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;
            if (foto is not null && ValidationHelper.ProblemaDeValidacion(foto) is { } fotoInvalida)
                return fotoInvalida;

            await using var context = await _fabrica.CreateDbContextAsync();
            await using var transaccion = await context.Database.BeginTransactionAsync();

            if (!await BloquearVehiculoAsync(context, id))
                return NoEncontrado();

            var actual = await context.VehiculoSalidas
                .AsNoTracking()
                .Where(v => v.VehiculoId == id)
                .Select(v => new { v.Discriminador, v.NumeroMovil, v.ImagenId })
                .FirstAsync();

            var numero = datos.NumeroMovil!.Trim();
            // Solo se controla si el número cambia: una repetición vieja no impide guardar lo demás.
            if (!string.Equals(numero, actual.NumeroMovil?.Trim(), StringComparison.OrdinalIgnoreCase)
                && await ExisteOtroConElNumeroAsync(context, numero, idExcluido: id))
                return NumeroRepetido(numero);
            if (await EncargadoInexistenteAsync(context, datos.EncargadoId))
                return EncargadoInexistente();
            // Una foto que quedó sin enlazar (el código anterior podía guardarla así) se vuelve a enlazar.
            int? fotoSinEnlazar = null;
            if (foto is null && actual.ImagenId is null)
            {
                fotoSinEnlazar = await context.ImagenesVehiculo
                    .Where(i => i.VehiculoId == id)
                    .Select(i => (int?)i.ImagenId)
                    .FirstOrDefaultAsync();
                if (fotoSinEnlazar is null)
                    return SinFoto();
            }

            var eraEmbarcacion = actual.Discriminador == TipoVehiculo.Embarcacion;
            if (eraEmbarcacion != datos.EsEmbarcacion)
            {
                if (!eraEmbarcacion && await UsadoComoMovilAsync(context, id) is { } enUso)
                    return enUso;

                // El tipo se cambia en la misma fila: la unidad conserva su id, su foto, su
                // encargado, sus incidentes y su historia. Los datos propios de un móvil quedan
                // guardados, sin mostrarse, mientras sea una embarcación.
                var nuevo = datos.EsEmbarcacion ? TipoVehiculo.Embarcacion : TipoVehiculo.Movil;
                await context.Database.ExecuteSqlAsync(
                    $"UPDATE Vehiculo SET Discriminador = {(int)nuevo} WHERE VehiculoId = {id}");
            }

            var vehiculo = await context.VehiculoSalidas.FirstAsync(v => v.VehiculoId == id);
            // Una embarcación que vuelve a ser móvil: el formulario no mostraba su ficha técnica,
            // que quedó guardada; solo se reemplaza lo que se cargó.
            Volcar(vehiculo, datos, numero, conservarFichaTecnica: eraEmbarcacion && !datos.EsEmbarcacion);
            if (fotoSinEnlazar is not null)
                vehiculo.ImagenId = fotoSinEnlazar;

            if (await GuardarAsync(context, numero) is { } problema)
                return problema;

            if (foto is not null)
                await GuardarFotoAsync(context, vehiculo, foto);

            await transaccion.CommitAsync();
            await RegistrarAutoriaAsync("editó", id);
            return Resultado.Ok();
        }

        public async Task<Resultado> CambiarEstadoAsync(int id, TipoEstadoMovil estado)
        {
            if (!Enum.IsDefined(estado))
                return Problema.Validacion(new Dictionary<string, string[]> { [string.Empty] = new[] { "El estado elegido no existe." } });

            await using var context = await _fabrica.CreateDbContextAsync();
            var cambiados = await context.VehiculoSalidas
                .Where(v => v.VehiculoId == id)
                .ExecuteUpdateAsync(s => s.SetProperty(v => v.Estado, estado));
            // Según la conexión, MySQL cuenta 0 filas si el estado ya era ese: se confirma que exista.
            if (cambiados == 0 && !await context.VehiculoSalidas.AnyAsync(v => v.VehiculoId == id))
                return NoEncontrado();

            await RegistrarAutoriaAsync($"pasó a {estado}", id);
            return Resultado.Ok();
        }

        /// <summary>
        /// Por qué un móvil no puede pasar a ser embarcación, o <c>null</c> si puede: las salidas,
        /// los movimientos de materiales y los equipos de comunicación apuntan a un móvil.
        /// </summary>
        private static async Task<Problema?> UsadoComoMovilAsync(BomberosDbContext context, int id)
        {
            var motivos = new List<string>();
            if (await context.MovilesSalida.AnyAsync(ms => ms.MovilId == id)
                || await context.BomberosSalida.AnyAsync(bs => bs.MovilId == id))
                motivos.Add("figura en salidas");
            if (await context.Movimientos.AnyAsync(m => EF.Property<int?>(m, "DestinoMovilVehiculoId") == id))
                motivos.Add("es destino de movimientos de materiales");
            if (await context.Moviles.AnyAsync(m => m.VehiculoId == id && m.EquipoId != null))
                motivos.Add("tiene un equipo de comunicación asignado");

            return motivos.Count == 0
                ? null
                : Problema.ReglaDeNegocio(CodigosDeVehiculos.TipoEnUso,
                    $"El móvil {string.Join(", ", motivos)}: no puede pasar a ser una embarcación.",
                    nameof(DatosDeVehiculo.EsEmbarcacion));
        }

        /// <summary>
        /// Crea la foto o reemplaza la que la unidad tiene. La busca también por el id de la
        /// unidad: el código anterior podía guardar una foto sin enlazarla.
        /// </summary>
        private static async Task GuardarFotoAsync(BomberosDbContext context, VehiculoSalida vehiculo, FotoDeVehiculo foto)
        {
            var imagen = vehiculo.ImagenId is int imagenId
                ? await context.ImagenesVehiculo.FirstOrDefaultAsync(i => i.ImagenId == imagenId)
                : null;
            imagen ??= await context.ImagenesVehiculo.FirstOrDefaultAsync(i => i.VehiculoId == vehiculo.VehiculoId);

            if (imagen is null)
            {
                imagen = new ImagenVehiculoSalida { VehiculoId = vehiculo.VehiculoId };
                context.ImagenesVehiculo.Add(imagen);
            }

            imagen.NombreImagen = foto.Nombre!.Trim();
            imagen.TipoImagen = foto.Tipo!;
            imagen.Base64Imagen = foto.Base64!;
            await context.SaveChangesAsync();

            if (vehiculo.ImagenId != imagen.ImagenId)
            {
                vehiculo.ImagenId = imagen.ImagenId;
                await context.SaveChangesAsync();
            }
        }

        /// <summary>
        /// Vuelca los datos del formulario en la unidad, incluidos los campos vacíos. Con
        /// <paramref name="conservarFichaTecnica"/>, un campo vacío de la ficha técnica del móvil
        /// conserva lo que tenía.
        /// </summary>
        private static void Volcar(VehiculoSalida vehiculo, DatosDeVehiculo datos, string numero, bool conservarFichaTecnica = false)
        {
            vehiculo.NumeroMovil = numero;
            vehiculo.Estado = datos.Estado!.Value;
            vehiculo.EncargadoId = datos.EncargadoId;
            vehiculo.Tipo = Limpiar(datos.Tipo);
            vehiculo.Marca = Limpiar(datos.Marca);
            vehiculo.Modelo = Limpiar(datos.Modelo);
            vehiculo.Año = datos.Año;
            vehiculo.Patente = Limpiar(datos.Patente);
            vehiculo.Combustible = Limpiar(datos.Combustible);
            vehiculo.FechaUltimoService = datos.FechaUltimoService;
            vehiculo.FechaProximoService = datos.FechaProximoService;
            vehiculo.Observaciones = Limpiar(datos.Observaciones);

            if (vehiculo is not Movil movil)
                return;

            T? Ficha<T>(T? nuevo, T? actual) where T : class => conservarFichaTecnica && nuevo is null ? actual : nuevo;
            T? FichaValor<T>(T? nuevo, T? actual) where T : struct => conservarFichaTecnica && nuevo is null ? actual : nuevo;

            movil.NumeroMotor = Ficha(Limpiar(datos.NumeroMotor), movil.NumeroMotor);
            movil.NumeroChasis = Ficha(Limpiar(datos.NumeroChasis), movil.NumeroChasis);
            movil.ModeloBomba = Ficha(Limpiar(datos.ModeloBomba), movil.ModeloBomba);
            movil.CantidadLitros = FichaValor(datos.CantidadLitros, movil.CantidadLitros);
            movil.TipoAceite = Ficha(Limpiar(datos.TipoAceite), movil.TipoAceite);
            movil.MarcaAceite = Ficha(Limpiar(datos.MarcaAceite), movil.MarcaAceite);
            movil.CantidadAceite = FichaValor(datos.CantidadAceite, movil.CantidadAceite);
            movil.ModeloFiltroAire = Ficha(Limpiar(datos.ModeloFiltroAire), movil.ModeloFiltroAire);
            movil.MedidasCubiertas = Ficha(Limpiar(datos.MedidasCubiertas), movil.MedidasCubiertas);
            movil.LibrasCubiertas = Ficha(Limpiar(datos.LibrasCubiertas), movil.LibrasCubiertas);
            movil.CajaVelocidades = FichaValor(datos.CajaVelocidades, movil.CajaVelocidades);
            movil.TensionCElectrico = FichaValor(datos.TensionCElectrico, movil.TensionCElectrico);
            movil.TipoDireccion = FichaValor(datos.TipoDireccion, movil.TipoDireccion);
            movil.MarcaBateria = Ficha(Limpiar(datos.MarcaBateria), movil.MarcaBateria);
            movil.FechaUltCambioBateria = FichaValor(datos.FechaUltCambioBateria, movil.FechaUltCambioBateria);
            movil.Kilometraje = FichaValor(datos.Kilometraje, movil.Kilometraje);
        }

        private static DatosDeVehiculo ADatos(VehiculoSalida v)
        {
            var datos = new DatosDeVehiculo
            {
                EsEmbarcacion = v is Embarcacion,
                NumeroMovil = v.NumeroMovil,
                Estado = v.Estado,
                EncargadoId = v.EncargadoId,
                Tipo = v.Tipo,
                Marca = v.Marca,
                Modelo = v.Modelo,
                Año = v.Año,
                Patente = v.Patente,
                Combustible = v.Combustible,
                FechaUltimoService = v.FechaUltimoService,
                FechaProximoService = v.FechaProximoService,
                Observaciones = v.Observaciones,
            };

            if (v is Movil m)
            {
                datos.NumeroMotor = m.NumeroMotor;
                datos.NumeroChasis = m.NumeroChasis;
                datos.ModeloBomba = m.ModeloBomba;
                datos.CantidadLitros = m.CantidadLitros;
                datos.TipoAceite = m.TipoAceite;
                datos.MarcaAceite = m.MarcaAceite;
                datos.CantidadAceite = m.CantidadAceite;
                datos.ModeloFiltroAire = m.ModeloFiltroAire;
                datos.MedidasCubiertas = m.MedidasCubiertas;
                datos.LibrasCubiertas = m.LibrasCubiertas;
                datos.CajaVelocidades = m.CajaVelocidades;
                datos.TensionCElectrico = m.TensionCElectrico;
                datos.TipoDireccion = m.TipoDireccion;
                datos.MarcaBateria = m.MarcaBateria;
                datos.FechaUltCambioBateria = m.FechaUltCambioBateria;
                datos.Kilometraje = m.Kilometraje;
            }

            return datos;
        }

        /// <summary>
        /// Si otra unidad tiene el mismo número, sin distinguir mayúsculas ni espacios en los
        /// extremos. El índice único de la columna frena además la carrera entre la comprobación y
        /// el guardado (<see cref="GuardarAsync"/>).
        /// </summary>
        private static Task<bool> ExisteOtroConElNumeroAsync(BomberosDbContext context, string numero, int? idExcluido)
        {
            var normalizado = numero.ToLower();
            return context.VehiculoSalidas.AnyAsync(v =>
                v.NumeroMovil != null &&
                v.NumeroMovil.Trim().ToLower() == normalizado &&
                (idExcluido == null || v.VehiculoId != idExcluido));
        }

        /// <summary>
        /// Guarda los cambios y convierte en problema lo que la base rechaza por una carrera: el
        /// número que otra operación cargó mientras tanto, el encargado que se borró, o la unidad
        /// que ya no existe.
        /// </summary>
        private static async Task<Problema?> GuardarAsync(BomberosDbContext context, string numero)
        {
            try
            {
                await context.SaveChangesAsync();
                return null;
            }
            catch (DbUpdateConcurrencyException)
            {
                return NoEncontrado();
            }
            catch (DbUpdateException ex) when (ErroresDeBase.EsValorRepetido(ex))
            {
                return NumeroRepetido(numero);
            }
            catch (DbUpdateException ex) when (ErroresDeBase.EsReferenciaInexistente(ex))
            {
                return EncargadoInexistente();
            }
        }

        private static async Task<bool> EncargadoInexistenteAsync(BomberosDbContext context, int? encargadoId) =>
            encargadoId is int id && !await context.Bomberos.AnyAsync(b => b.FichaId == id);

        /// <summary>
        /// Bloquea la fila de la unidad hasta el fin de la transacción, así dos ediciones de la
        /// misma unidad se hacen de a una. Devuelve <c>false</c> si no existe.
        /// </summary>
        private static async Task<bool> BloquearVehiculoAsync(BomberosDbContext context, int id)
        {
            var filas = await context.Database
                .SqlQuery<int>($"SELECT VehiculoId AS Value FROM Vehiculo WHERE VehiculoId = {id} AND Discriminador IN ({(int)TipoVehiculo.Movil}, {(int)TipoVehiculo.Embarcacion}) FOR UPDATE")
                .ToListAsync();
            return filas.Count > 0;
        }

        private static int PrimerNumero(string texto)
        {
            var numero = Regex.Match(texto, @"\d+");
            return numero.Success && int.TryParse(numero.Value, out var valor) ? valor : int.MaxValue;
        }

        private static string? Limpiar(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();

        // La entidad no tiene columna de autor: quién hizo el cambio queda en el registro.
        private async Task RegistrarAutoriaAsync(string accion, int vehiculoId)
        {
            var actor = await _usuarioActual.ObtenerAsync();
            _logger.LogInformation("El usuario {Actor} {Accion} la unidad {VehiculoId}.", actor?.UsuarioId, accion, vehiculoId);
        }

        private static Problema NoEncontrado() =>
            Problema.NoEncontrado(CodigosDeVehiculos.NoEncontrado, "No se encontró la unidad.");

        private static Problema SinFoto() =>
            Problema.ReglaDeNegocio(CodigosDeVehiculos.SinFoto, "Cargá una foto de la unidad.");

        private static Problema EncargadoInexistente() =>
            Problema.ReglaDeNegocio(CodigosDeVehiculos.EncargadoInexistente, "El bombero elegido como encargado ya no existe.",
                nameof(DatosDeVehiculo.EncargadoId));

        private static Problema NumeroRepetido(string numero) =>
            Problema.Conflicto(CodigosDeVehiculos.NumeroRepetido, $"Ya hay una unidad con el número \"{numero}\".",
                nameof(DatosDeVehiculo.NumeroMovil));
    }
}
