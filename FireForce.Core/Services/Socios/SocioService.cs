using FireForce.Core.Services.Comun;
using FireForce.Data;
using FireForce.Data.Models.Socios;
using FireForce.Data.Models.Socios.Componentes;
using FireForce.Shared.DTOs.Socios;
using FireForce.Shared.Enums.Discriminadores;
using FireForce.Shared.Enums.Socios;
using FireForce.Shared.Resultados;
using FireForce.Shared.Services;
using FireForce.Shared.Validacion;
using Microsoft.EntityFrameworkCore;
using IUsuarioActual = FireForce.Client.Services.IUsuarioActual;

namespace FireForce.Core.Services.Socios
{
    /// <inheritdoc cref="ISocioService"/>
    public class SocioService : ISocioService
    {
        private readonly IDbContextFactory<BomberosDbContext> _fabrica;
        private readonly IUsuarioActual _usuarioActual;
        private readonly ILogger<SocioService> _logger;

        public SocioService(IDbContextFactory<BomberosDbContext> fabrica, IUsuarioActual usuarioActual, ILogger<SocioService> logger)
        {
            _fabrica = fabrica;
            _usuarioActual = usuarioActual;
            _logger = logger;
        }

        public async Task<IReadOnlyList<SocioParaLista>> BuscarAsync(TipoEstadoSocio estado, string? texto)
        {
            await using var context = await _fabrica.CreateDbContextAsync();

            var consulta = context.Socios.AsNoTracking().Where(s => s.EstadoSocio == estado);

            if (!string.IsNullOrWhiteSpace(texto))
            {
                var termino = texto.Trim().ToLower();
                consulta = consulta.Where(s =>
                    ((s.Nombre ?? "") + " " + (s.Apellido ?? "")).ToLower().Contains(termino) ||
                    (s.DocumentoOCUIT != null && s.DocumentoOCUIT.ToLower().Contains(termino)) ||
                    s.NroSocio.ToString().Contains(termino));
            }

            return await consulta
                .OrderBy(s => s.NroSocio)
                .Select(s => new SocioParaLista
                {
                    Id = s.Id,
                    NroSocio = s.NroSocio,
                    NombreYApellidoSiVa = (s.Nombre ?? "") + " " + (s.Apellido ?? ""),
                    DocumentoOCUIT = s.DocumentoOCUIT,
                    Tipo = s.Tipo ?? default,
                    Zona = s.Zona ?? Zona.Ninguna,
                    Estado = s.EstadoSocio ?? default,
                })
                .ToListAsync();
        }

        public async Task<IReadOnlyList<SocioParaSelector>> ObtenerParaSelectorAsync()
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            return await context.Socios
                .AsNoTracking()
                .OrderBy(s => s.NroSocio)
                .Select(s => new SocioParaSelector(s.Id, s.NroSocio, s.Nombre, s.Apellido))
                .ToListAsync();
        }

        public async Task<Resultado<SocioDetalle>> ObtenerDetalleAsync(int id)
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            var detalle = await context.Socios
                .AsNoTracking()
                .Where(s => s.Id == id)
                .Select(s => new SocioDetalle
                {
                    Id = s.Id,
                    Tipo = s.Tipo ?? default,
                    NroSocio = s.NroSocio,
                    Nombre = s.Nombre,
                    Apellido = s.Apellido,
                    DocumentoOCUIT = s.DocumentoOCUIT,
                    FechaNacimiento = s.FechaNacimiento,
                    Direccion = s.Direccion,
                    DireccionSecundaria = s.DireccionSecundaria,
                    NotaAdicional = s.NotaAdicional,
                    Zona = s.Zona,
                    FechaIngreso = s.FechaIngreso,
                    Ocupacion = s.Ocupacion,
                    Telefono = s.Telefono,
                    Email = s.Email,
                    MontoCuota = s.MontoCuota,
                    FrecuenciaDePago = s.FrecuenciaDePago,
                    FormaPago = s.FormaPago,
                    EstadoSocio = s.EstadoSocio,
                })
                .FirstOrDefaultAsync();

            if (detalle is null)
                return NoEncontrado();
            return Resultado.ConValor(detalle);
        }

        public async Task<Resultado<DatosDeSocio>> ObtenerParaEditarAsync(int id)
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            var socio = await context.Socios.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
            if (socio is null)
                return NoEncontrado();

            DatosDeSocio datos = socio.Tipo == TipoSocio.Empresa
                ? new DatosDeSocioEmpresa { CUIT = socio.DocumentoOCUIT }
                : new DatosDeSocioPersona
                {
                    Documento = socio.DocumentoOCUIT,
                    Apellido = socio.Apellido,
                    FechaNacimiento = socio.FechaNacimiento,
                };

            datos.NroSocio = socio.NroSocio;
            datos.Nombre = socio.Nombre;
            datos.Direccion = socio.Direccion;
            datos.Latitud = socio.Latitud;
            datos.Longitud = socio.Longitud;
            datos.DireccionSecundaria = socio.DireccionSecundaria;
            datos.LatitudSecundaria = socio.LatitudSecundaria;
            datos.LongitudSecundaria = socio.LongitudSecundaria;
            datos.NotaAdicional = socio.NotaAdicional;
            datos.Zona = socio.Zona;
            datos.FechaIngreso = socio.FechaIngreso;
            datos.Ocupacion = socio.Ocupacion;
            datos.EstadoSocio = socio.EstadoSocio;
            datos.Telefono = socio.Telefono;
            datos.Email = socio.Email;
            datos.CuotaValor = socio.MontoCuota;
            datos.FrecuenciaPago = socio.FrecuenciaDePago;
            datos.FormaPago = socio.FormaPago;

            return Resultado.ConValor(datos);
        }

        public async Task<int> ObtenerProximoNumeroAsync()
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            return await ProximoNumeroAsync(context);
        }

        public async Task<Resultado<int>> AgregarAsync(DatosDeSocio datos)
        {
            ArgumentNullException.ThrowIfNull(datos);

            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            await using var context = await _fabrica.CreateDbContextAsync();

            var documento = Documento(datos);
            if (documento != null && await context.Socios.AnyAsync(s => s.DocumentoOCUIT == documento))
                return DocumentoRepetido(datos, documento);

            // Como siempre: si el número ya está tomado, el alta usa el próximo libre. Ahora se avisa.
            var advertencias = new List<Advertencia>();
            var numero = datos.NroSocio!.Value;
            if (await context.Socios.AnyAsync(s => s.NroSocio == numero))
            {
                var pedido = numero;
                numero = await ProximoNumeroAsync(context);
                advertencias.Add(new Advertencia(CodigosDeSocios.NumeroReasignado,
                    $"El número {pedido} ya era de otro socio: se le asignó el {numero}."));
            }

            var socio = new Socio { NroSocio = numero };
            CopiarDatos(datos, socio);

            // El primer movimiento de cuota y de estado, en el mismo guardado que el socio.
            socio.Historial.Add(new MovimientoCambioCuota
            {
                FechaDesde = socio.FechaIngresoSistemaNuevo,
                FechaHasta = null,
                Monto = socio.MontoCuota,
                FormaDePago = socio.FormaPago ?? FormaDePago.Efectivo,
                FrecuenciaDePago = socio.FrecuenciaDePago ?? FrecuenciaPago.Mensual,
                Motivo = "Alta de socio en el sistema (Cuota)",
            });
            socio.Historial.Add(new MovimientoCambioEstado
            {
                FechaDesde = socio.FechaIngresoSistemaNuevo,
                FechaHasta = null,
                Estado = socio.EstadoSocio ?? TipoEstadoSocio.Activo,
                Motivo = "Alta de socio en el sistema (Estado)",
            });

            context.Socios.Add(socio);
            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ErroresDeBase.EsValorRepetido(ex))
            {
                // Otra persona dio de alta un socio con ese número entre la comprobación y el guardado.
                return NumeroRepetido(numero);
            }

            await RegistrarAutoriaAsync("dio de alta", socio.Id);
            return Resultado.ConValor(socio.Id, advertencias);
        }

        public async Task<Resultado> EditarAsync(int id, DatosDeSocio datos)
        {
            ArgumentNullException.ThrowIfNull(datos);

            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            await using var context = await _fabrica.CreateDbContextAsync();
            await using var transaccion = await context.Database.BeginTransactionAsync();

            // Se bloquea el socio: dos ediciones a la vez cerrarían dos veces el mismo movimiento.
            if (!await BloquearSocioAsync(context, id))
                return NoEncontrado();

            var socio = await context.Socios.FirstAsync(s => s.Id == id);

            var numero = datos.NroSocio!.Value;
            if (socio.NroSocio != numero && await context.Socios.AnyAsync(s => s.NroSocio == numero && s.Id != id))
                return NumeroRepetido(numero);

            var documento = Documento(datos);
            if (documento != null && socio.DocumentoOCUIT != documento
                && await context.Socios.AnyAsync(s => s.DocumentoOCUIT == documento && s.Id != id))
                return DocumentoRepetido(datos, documento);

            var estadoAnterior = socio.EstadoSocio;
            var cambioLaCuota = socio.MontoCuota != datos.CuotaValor
                || socio.FrecuenciaDePago != datos.FrecuenciaPago
                || socio.FormaPago != datos.FormaPago;

            socio.NroSocio = numero;
            CopiarDatos(datos, socio);

            if (cambioLaCuota)
            {
                await AbrirMovimientoAsync(context, socio.Id, new MovimientoCambioCuota
                {
                    Monto = socio.MontoCuota,
                    FormaDePago = socio.FormaPago ?? FormaDePago.Efectivo,
                    FrecuenciaDePago = socio.FrecuenciaDePago ?? FrecuenciaPago.Mensual,
                });
            }

            if (estadoAnterior != socio.EstadoSocio)
            {
                await AbrirMovimientoAsync(context, socio.Id, new MovimientoCambioEstado
                {
                    Estado = socio.EstadoSocio ?? TipoEstadoSocio.Activo,
                    Motivo = $"Cambio de estado de {estadoAnterior} a {socio.EstadoSocio}",
                });
            }

            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ErroresDeBase.EsValorRepetido(ex))
            {
                return NumeroRepetido(numero);
            }
            await transaccion.CommitAsync();

            await RegistrarAutoriaAsync("editó", id);
            return Resultado.Ok();
        }

        public async Task<Resultado> CambiarEstadoAsync(int id, TipoEstadoSocio estado)
        {
            if (!Enum.IsDefined(estado))
                return Problema.Validacion(new Dictionary<string, string[]> { [string.Empty] = new[] { "El estado elegido no existe." } });

            await using var context = await _fabrica.CreateDbContextAsync();
            await using var transaccion = await context.Database.BeginTransactionAsync();

            if (!await BloquearSocioAsync(context, id))
                return NoEncontrado();

            var socio = await context.Socios.FirstAsync(s => s.Id == id);
            if (socio.EstadoSocio == estado)
                return Resultado.Ok();

            await AbrirMovimientoAsync(context, id, new MovimientoCambioEstado
            {
                Estado = estado,
                Motivo = $"Cambio de estado de {socio.EstadoSocio} a {estado}",
            });
            socio.EstadoSocio = estado;

            await context.SaveChangesAsync();
            await transaccion.CommitAsync();

            await RegistrarAutoriaAsync($"pasó a {estado}", id);
            return Resultado.Ok();
        }

        public async Task<IReadOnlyList<SocioParaCobranza>> ObtenerParaCobranzaAsync()
        {
            await using var context = await _fabrica.CreateDbContextAsync();

            var socios = await context.Socios
                .AsNoTracking()
                .Where(s => s.FormaPago == FormaDePago.Efectivo)
                .ToListAsync();

            var saldos = await CalculadoraDeSaldo.CalcularSaldosAsync(context, socios.Select(s => s.Id).ToList());

            return socios
                .Select(s => new SocioParaCobranza
                {
                    SocioId = s.Id,
                    NumeroSocio = s.NroSocio,
                    NombreApellidoONombreEmpresa = s.Tipo == TipoSocio.Persona
                        ? $"{s.Apellido}, {s.Nombre}"
                        : s.Nombre ?? "Sin nombre",
                    DocumentoORazonSocial = s.DocumentoOCUIT ?? "Sin documento",
                    Domicilio = s.Direccion ?? "Sin dirección",
                    DomicilioSecundario = s.DireccionSecundaria,
                    Saldo = saldos.GetValueOrDefault(s.Id, 0m),
                    Latitud = s.Latitud.HasValue ? (decimal?)s.Latitud.Value : null,
                    Longitud = s.Longitud.HasValue ? (decimal?)s.Longitud.Value : null,
                    LatitudSecundaria = s.LatitudSecundaria.HasValue ? (decimal?)s.LatitudSecundaria.Value : null,
                    LongitudSecundaria = s.LongitudSecundaria.HasValue ? (decimal?)s.LongitudSecundaria.Value : null,
                    NotaAdicional = s.NotaAdicional,
                    Telefono = s.Telefono,
                    MontoCuota = (decimal)s.MontoCuota,
                    Zona = s.Zona,
                })
                .OrderBy(s => s.Saldo)
                .ThenBy(s => s.NombreApellidoONombreEmpresa)
                .ToList();
        }

        public async Task<IReadOnlyList<SocioParaImprimir>> ObtenerParaListaImpresaAsync(Zona? zona, bool incluirInactivos)
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            var consulta = context.Socios.AsNoTracking();

            if (zona is Zona z)
                consulta = consulta.Where(s => s.Zona.HasValue && s.Zona.Value.HasFlag(z));

            if (!incluirInactivos)
                consulta = consulta.Where(s => s.EstadoSocio != TipoEstadoSocio.Inactivo);

            return await ParaImprimirAsync(consulta);
        }

        public async Task<IReadOnlyList<SocioParaImprimir>> ObtenerParaCobranzaAnualAsync(Zona zona)
        {
            if (zona == Zona.Ninguna)
                return Array.Empty<SocioParaImprimir>();

            await using var context = await _fabrica.CreateDbContextAsync();
            return await ParaImprimirAsync(context.Socios.AsNoTracking()
                .Where(s => s.Zona.HasValue && s.Zona.Value.HasFlag(zona)));
        }

        public async Task<IReadOnlyList<SocioParaImprimir>> ObtenerParaBonosAsync(Zona zona, int mes)
        {
            if (zona == Zona.Ninguna || mes is < 1 or > 12)
                return Array.Empty<SocioParaImprimir>();

            await using var context = await _fabrica.CreateDbContextAsync();
            var socios = await ParaImprimirAsync(context.Socios.AsNoTracking()
                .Where(s => s.EstadoSocio != TipoEstadoSocio.Inactivo)
                .Where(s => s.Zona.HasValue && s.Zona.Value.HasFlag(zona)));

            return socios.Where(s => CalendarioDeCuotas.CorrespondeAlMes(s.FrecuenciaDePago, mes)).ToList();
        }

        private static async Task<IReadOnlyList<SocioParaImprimir>> ParaImprimirAsync(IQueryable<Socio> consulta)
        {
            var socios = await consulta
                .OrderBy(s => s.NroSocio)
                .Select(s => new SocioParaImprimir
                {
                    NroSocio = s.NroSocio,
                    Tipo = s.Tipo,
                    Nombre = s.Nombre,
                    Apellido = s.Apellido,
                    DocumentoOCUIT = s.DocumentoOCUIT,
                    Direccion = s.Direccion,
                    DireccionSecundaria = s.DireccionSecundaria,
                    NotaAdicional = s.NotaAdicional,
                    Telefono = s.Telefono,
                    Zona = s.Zona,
                    FrecuenciaDePago = s.FrecuenciaDePago,
                    MontoCuota = s.MontoCuota,
                    EstadoSocio = s.EstadoSocio,
                })
                .ToListAsync();

            return socios.Select(s => s with { MesesDeCobro = CalendarioDeCuotas.MesesDeCobro(s.FrecuenciaDePago) }).ToList();
        }

        /// <summary>
        /// Abre un movimiento nuevo de historial y cierra el vigente del mismo tipo, como hacía
        /// <c>HistorialSocioService.CrearMovimientoSocio</c>: empieza ahora (UTC) y el anterior
        /// termina en ese mismo instante.
        /// </summary>
        private static async Task AbrirMovimientoAsync(BomberosDbContext context, int socioId, MovimientoSocio movimiento)
        {
            movimiento.SocioId = socioId;
            movimiento.FechaDesde = DateTime.UtcNow;
            movimiento.FechaHasta = null;

            MovimientoSocio? anterior = movimiento switch
            {
                MovimientoCambioEstado => await context.HistorialSocios.OfType<MovimientoCambioEstado>()
                    .Where(m => m.SocioId == socioId && m.FechaHasta == null).FirstOrDefaultAsync(),
                MovimientoCambioCuota => await context.HistorialSocios.OfType<MovimientoCambioCuota>()
                    .Where(m => m.SocioId == socioId && m.FechaHasta == null).FirstOrDefaultAsync(),
                _ => null,
            };
            if (anterior != null)
                anterior.FechaHasta = movimiento.FechaDesde;

            context.HistorialSocios.Add(movimiento);
        }

        private static void CopiarDatos(DatosDeSocio datos, Socio socio)
        {
            socio.Nombre = datos.Nombre;
            socio.Direccion = datos.Direccion;
            socio.Latitud = datos.Latitud;
            socio.Longitud = datos.Longitud;
            socio.DireccionSecundaria = datos.DireccionSecundaria;
            socio.LatitudSecundaria = datos.LatitudSecundaria;
            socio.LongitudSecundaria = datos.LongitudSecundaria;
            socio.NotaAdicional = datos.NotaAdicional;
            socio.Zona = datos.Zona;
            socio.FechaIngreso = datos.FechaIngreso;
            socio.Ocupacion = datos.Ocupacion;
            socio.Telefono = datos.Telefono;
            socio.Email = datos.Email;
            socio.EstadoSocio = datos.EstadoSocio;
            socio.MontoCuota = datos.CuotaValor!.Value;
            socio.FrecuenciaDePago = datos.FrecuenciaPago;
            socio.FormaPago = datos.FormaPago;

            switch (datos)
            {
                case DatosDeSocioPersona persona:
                    socio.Tipo = TipoSocio.Persona;
                    socio.DocumentoOCUIT = persona.Documento;
                    socio.Apellido = persona.Apellido;
                    socio.FechaNacimiento = persona.FechaNacimiento;
                    break;
                case DatosDeSocioEmpresa empresa:
                    socio.Tipo = TipoSocio.Empresa;
                    socio.DocumentoOCUIT = empresa.CUIT;
                    break;
            }
        }

        private static string? Documento(DatosDeSocio datos) => datos switch
        {
            DatosDeSocioPersona persona => persona.Documento,
            DatosDeSocioEmpresa empresa => empresa.CUIT,
            _ => null,
        };

        private static async Task<int> ProximoNumeroAsync(BomberosDbContext context) =>
            (await context.Socios.MaxAsync(s => (int?)s.NroSocio) ?? 0) + 1;

        private static async Task<bool> BloquearSocioAsync(BomberosDbContext context, int id)
        {
            var filas = await context.Database
                .SqlQuery<int>($"SELECT Id AS Value FROM Socios WHERE Id = {id} FOR UPDATE")
                .ToListAsync();
            return filas.Count > 0;
        }

        // La tabla no tiene columna de autor: quién hizo el cambio queda en el registro.
        private async Task RegistrarAutoriaAsync(string accion, int socioId)
        {
            var actor = await _usuarioActual.ObtenerAsync();
            _logger.LogInformation("El usuario {Actor} {Accion} el socio {SocioId}.", actor?.UsuarioId, accion, socioId);
        }

        private static Problema NoEncontrado() =>
            Problema.NoEncontrado(CodigosDeSocios.NoEncontrado, "No se encontró el socio.");

        private static Problema NumeroRepetido(int numero) =>
            Problema.Conflicto(CodigosDeSocios.NumeroRepetido,
                $"El número de socio {numero} ya es de otro socio.",
                nameof(DatosDeSocio.NroSocio));

        private static Problema DocumentoRepetido(DatosDeSocio datos, string documento) =>
            Problema.Conflicto(CodigosDeSocios.DocumentoRepetido,
                datos is DatosDeSocioEmpresa
                    ? $"Ya existe un socio con el CUIT {documento}."
                    : $"Ya existe un socio con el documento {documento}.",
                datos is DatosDeSocioEmpresa ? nameof(DatosDeSocioEmpresa.CUIT) : nameof(DatosDeSocioPersona.Documento));
    }
}
