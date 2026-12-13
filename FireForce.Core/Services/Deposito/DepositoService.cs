using FireForce.Core.Services.Comun;
using FireForce.Data;
using FireForce.Data.Models.Objetos;
using FireForce.Data.Models.Objetos.Componentes;
using FireForce.Shared.DTOs.Deposito;
using FireForce.Shared.Enums;
using FireForce.Shared.Resultados;
using FireForce.Shared.Services;
using FireForce.Shared.Validacion;
using Microsoft.EntityFrameworkCore;

namespace FireForce.Core.Services.Deposito
{
    /// <inheritdoc cref="IDepositoService"/>
    public class DepositoService : IDepositoService
    {
        private readonly IDbContextFactory<BomberosDbContext> _fabrica;
        private readonly IUsuarioActual _usuarioActual;
        private readonly ILogger<DepositoService> _logger;

        public DepositoService(IDbContextFactory<BomberosDbContext> fabrica, IUsuarioActual usuarioActual, ILogger<DepositoService> logger)
        {
            _fabrica = fabrica;
            _usuarioActual = usuarioActual;
            _logger = logger;
        }

        // ---------------------------------------------------------------------
        //  Materiales
        // ---------------------------------------------------------------------

        public async Task<IReadOnlyList<MaterialParaLista>> ObtenerMaterialesAsync()
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            return await context.Materiales
                .AsNoTracking()
                .OrderBy(m => m.Descripcion)
                .Select(m => new MaterialParaLista(m.MaterialId, m.FechaAlta, m.Descripcion, m.Rubro, m.Stock, m.Codigo))
                .ToListAsync();
        }

        public async Task<Resultado<DatosDeMaterial>> ObtenerParaEditarAsync(int materialId)
        {
            await using var context = await _fabrica.CreateDbContextAsync();
            var datos = await context.Materiales
                .AsNoTracking()
                .Where(m => m.MaterialId == materialId)
                .Select(m => new DatosDeMaterial
                {
                    Descripcion = m.Descripcion,
                    Codigo = m.Codigo,
                    Stock = m.Stock,
                    StockAlAbrir = m.Stock,
                    Rubro = m.Rubro,
                    FechaAlta = m.FechaAlta
                })
                .FirstOrDefaultAsync();

            return datos is null ? MaterialNoEncontrado() : Resultado.ConValor(datos);
        }

        public async Task<Resultado<int>> AgregarMaterialAsync(DatosDeMaterial datos)
        {
            ArgumentNullException.ThrowIfNull(datos);

            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            await using var context = await _fabrica.CreateDbContextAsync();
            await using var transaccion = await context.Database.BeginTransactionAsync();

            var material = new Material
            {
                Descripcion = datos.Descripcion!.Trim(),
                Stock = datos.Stock!.Value,
                Rubro = datos.Rubro!.Value,
                FechaAlta = datos.FechaAlta!.Value
            };
            context.Materiales.Add(material);
            await context.SaveChangesAsync();

            // El código sale del número del material, que se conoce recién al guardarlo. Un código
            // editado a mano puede coincidir con el que toca ahora: el alta no sigue, y la próxima
            // genera otro, porque el número no se reutiliza.
            var numero = material.MaterialId.ToString("D12");
            var codigo = $"{numero[..3]}-{numero[3..6]}-{numero[6..9]}-{numero[9..12]}";
            if (await context.Materiales.AnyAsync(m => m.MaterialId != material.MaterialId && m.Codigo != null && m.Codigo.Trim() == codigo))
                return CodigoGeneradoRepetido(codigo);

            material.Codigo = codigo;
            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ErroresDeBase.EsValorRepetido(ex))
            {
                return CodigoGeneradoRepetido(codigo);
            }
            await transaccion.CommitAsync();

            await RegistrarAutoriaAsync("dio de alta el material", material.MaterialId);
            return Resultado.ConValor(material.MaterialId);
        }

        public async Task<Resultado> EditarMaterialAsync(int materialId, DatosDeMaterial datos)
        {
            ArgumentNullException.ThrowIfNull(datos);

            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            var codigo = datos.Codigo?.Trim();
            if (string.IsNullOrEmpty(codigo))
                return Problema.ReglaDeNegocio(CodigosDeDeposito.CodigoObligatorio, "El código es obligatorio.", nameof(DatosDeMaterial.Codigo));

            await using var context = await _fabrica.CreateDbContextAsync();

            var material = await context.Materiales.FirstOrDefaultAsync(m => m.MaterialId == materialId);
            if (material is null)
                return MaterialNoEncontrado();

            var codigoNormalizado = codigo.ToLower();
            if (await context.Materiales.AnyAsync(m => m.MaterialId != materialId && m.Codigo != null && m.Codigo.Trim().ToLower() == codigoNormalizado))
                return Problema.Conflicto(CodigosDeDeposito.CodigoRepetido,
                    $"Ya hay otro material con el código \"{codigo}\".", nameof(DatosDeMaterial.Codigo));

            material.Descripcion = datos.Descripcion!.Trim();
            material.Codigo = codigo;
            material.Rubro = datos.Rubro!.Value;
            material.FechaAlta = datos.FechaAlta!.Value;

            await using var transaccion = await context.Database.BeginTransactionAsync();

            // El stock se guarda solo si la persona lo cambió, y solo si sigue siendo el que vio al
            // abrir el formulario: así una edición no pisa un movimiento registrado mientras tanto.
            var stockNuevo = datos.Stock!.Value;
            if (datos.StockAlAbrir is not int stockAlAbrir || stockNuevo != stockAlAbrir)
            {
                var actualizados = await context.Materiales
                    .Where(m => m.MaterialId == materialId && (datos.StockAlAbrir == null || m.Stock == datos.StockAlAbrir))
                    .ExecuteUpdateAsync(s => s.SetProperty(m => m.Stock, stockNuevo));
                if (actualizados == 0)
                    return Problema.Conflicto(CodigosDeDeposito.StockCambiado,
                        $"El stock cambió mientras tanto: ahora es {await StockActualAsync(context, materialId)}. Revisalo y volvé a guardar.",
                        nameof(DatosDeMaterial.Stock));
            }

            // El stock no se guarda desde la entidad: o no cambió, o ya lo guardó el ExecuteUpdate.
            context.Entry(material).Property(m => m.Stock).IsModified = false;
            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ErroresDeBase.EsValorRepetido(ex))
            {
                // Otra persona guardó el mismo código entre la comprobación y el guardado.
                return Problema.Conflicto(CodigosDeDeposito.CodigoRepetido,
                    $"Ya hay otro material con el código \"{codigo}\".", nameof(DatosDeMaterial.Codigo));
            }
            await transaccion.CommitAsync();

            await RegistrarAutoriaAsync("editó el material", materialId);
            return Resultado.Ok();
        }

        // ---------------------------------------------------------------------
        //  Movimientos
        // ---------------------------------------------------------------------

        public async Task<IReadOnlyList<MovimientoParaLista>> ObtenerMovimientosAsync(FiltroDeMovimientos? filtro = null)
        {
            await using var context = await _fabrica.CreateDbContextAsync();

            IQueryable<MovimientoMaterial> consulta = context.Movimientos.AsNoTracking();
            if (filtro?.BomberoId is int bomberoId)
                consulta = consulta.Where(m => m.DestinoBombero != null && m.DestinoBombero.FichaId == bomberoId);
            if (filtro?.MovilId is int movilId)
                consulta = consulta.Where(m => m.DestinoMovil != null && m.DestinoMovil.VehiculoId == movilId);
            if (filtro?.MaterialId is int materialId)
                consulta = consulta.Where(m => m.MaterialId == materialId);

            var filas = await consulta
                .OrderByDescending(m => m.FechaIngreso)
                .ThenByDescending(m => m.MovimientoMaterialId)
                .Select(m => new
                {
                    m.MovimientoMaterialId,
                    m.FechaIngreso,
                    m.TipoMovimiento,
                    Material = m.Material != null ? m.Material.Descripcion : null,
                    m.Cantidad,
                    BomberoNombre = m.DestinoBombero != null ? m.DestinoBombero.Usuario.Nombre : null,
                    BomberoApellido = m.DestinoBombero != null ? m.DestinoBombero.Usuario.Apellido : null,
                    NumeroMovil = m.DestinoMovil != null ? m.DestinoMovil.NumeroMovil : null,
                    TieneMovil = m.DestinoMovil != null,
                    m.EsComisionDirectiva
                })
                .ToListAsync();

            return filas
                .Select(f => new MovimientoParaLista(
                    f.MovimientoMaterialId,
                    f.FechaIngreso,
                    f.TipoMovimiento,
                    f.Material ?? "—",
                    f.Cantidad,
                    Destino(f.BomberoApellido, f.BomberoNombre, f.TieneMovil, f.NumeroMovil, f.EsComisionDirectiva)))
                .ToList();
        }

        /// <summary>Todos los destinos del movimiento, que pueden ser más de uno, o "No asignado".</summary>
        private static string Destino(string? apellido, string? nombre, bool tieneMovil, string? numeroMovil, bool comision)
        {
            var destinos = new List<string>();
            if (apellido is not null || nombre is not null)
                destinos.Add($"{apellido}, {nombre}");
            if (tieneMovil)
                destinos.Add($"Móvil {numeroMovil}");
            if (comision)
                destinos.Add("Comisión Directiva");
            return destinos.Count == 0 ? "No asignado" : string.Join(" · ", destinos);
        }

        public async Task<Resultado<int>> RegistrarMovimientoAsync(DatosDeMovimiento datos)
        {
            ArgumentNullException.ThrowIfNull(datos);

            if (ValidationHelper.ProblemaDeValidacion(datos) is { } invalido)
                return invalido;

            var tipo = datos.Tipo!.Value;
            var cantidad = datos.Cantidad!.Value;
            var materialId = datos.MaterialId!.Value;

            await using var context = await _fabrica.CreateDbContextAsync();

            var material = await context.Materiales.FirstOrDefaultAsync(m => m.MaterialId == materialId);
            if (material is null)
                return Problema.ReglaDeNegocio(CodigosDeDeposito.MaterialNoEncontrado,
                    "El material elegido ya no existe.", nameof(DatosDeMovimiento.MaterialId));

            var bombero = datos.BomberoId is int bomberoId
                ? await context.Bomberos.IgnoreAutoIncludes().FirstOrDefaultAsync(b => b.FichaId == bomberoId)
                : null;
            if (datos.BomberoId is not null && bombero is null)
                return Problema.ReglaDeNegocio(CodigosDeDeposito.BomberoInexistente,
                    "El bombero elegido ya no existe.", nameof(DatosDeMovimiento.BomberoId));

            // El destino es un móvil: una embarcación de la flota no recibe materiales.
            var movil = datos.MovilId is int movilId
                ? await context.Moviles.FirstOrDefaultAsync(m => m.VehiculoId == movilId)
                : null;
            if (datos.MovilId is not null && movil is null)
                return Problema.ReglaDeNegocio(CodigosDeDeposito.MovilInexistente,
                    "El móvil elegido ya no existe.", nameof(DatosDeMovimiento.MovilId));

            // Cómo cambia el stock, según el comportamiento que ya tenía el servicio. Qué
            // movimientos descuentan stock es una pregunta abierta para el PO.
            var diferencia = tipo switch
            {
                TipoMovimiento.Entrada => cantidad,
                TipoMovimiento.Entrada_Salida => 0,
                _ => -cantidad
            };

            await using var transaccion = await context.Database.BeginTransactionAsync();

            // El stock se cambia en la base, solo si alcanza: dos movimientos simultáneos sobre el
            // mismo material no lo pueden dejar negativo.
            if (diferencia > 0 && (long)material.Stock + diferencia > int.MaxValue)
                return Problema.ReglaDeNegocio(CodigosDeDeposito.StockExcedido,
                    "La cantidad supera el stock máximo que se puede registrar.", nameof(DatosDeMovimiento.Cantidad));

            if (diferencia != 0)
            {
                var actualizados = await context.Materiales
                    .Where(m => m.MaterialId == materialId && m.Stock + diferencia >= 0)
                    .ExecuteUpdateAsync(s => s.SetProperty(m => m.Stock, m => m.Stock + diferencia));
                if (actualizados == 0)
                    return Problema.ReglaDeNegocio(CodigosDeDeposito.StockInsuficiente,
                        $"No hay stock suficiente de {material.Descripcion}: quedan {await StockActualAsync(context, materialId)}.",
                        nameof(DatosDeMovimiento.Cantidad));
            }

            var movimiento = new MovimientoMaterial
            {
                TipoMovimiento = tipo,
                Cantidad = cantidad,
                FechaIngreso = DateTime.Now,
                Observaciones = string.IsNullOrWhiteSpace(datos.Observaciones) ? null : datos.Observaciones.Trim(),
                EsComisionDirectiva = datos.ParaComisionDirectiva,
                Material = material,
                DestinoBombero = bombero,
                DestinoMovil = movil
            };
            context.Movimientos.Add(movimiento);

            // El material ya se actualizó con ExecuteUpdate: no se vuelve a guardar desde acá.
            context.Entry(material).State = EntityState.Unchanged;
            await context.SaveChangesAsync();
            await transaccion.CommitAsync();

            await RegistrarAutoriaAsync("registró el movimiento", movimiento.MovimientoMaterialId);
            return Resultado.ConValor(movimiento.MovimientoMaterialId);
        }

        // ---------------------------------------------------------------------
        //  Apoyo
        // ---------------------------------------------------------------------

        private static async Task<int> StockActualAsync(BomberosDbContext context, int materialId) =>
            await context.Materiales.Where(m => m.MaterialId == materialId).Select(m => m.Stock).FirstOrDefaultAsync();

        // Las entidades no tienen columna de autor: quién hizo el cambio queda en el registro.
        private async Task RegistrarAutoriaAsync(string accion, int id)
        {
            var actor = await _usuarioActual.ObtenerAsync();
            _logger.LogInformation("El usuario {Actor} {Accion} {Id} del depósito.", actor?.UsuarioId, accion, id);
        }

        private static Problema CodigoGeneradoRepetido(string codigo) =>
            Problema.Conflicto(CodigosDeDeposito.CodigoGeneradoRepetido,
                $"El código {codigo}, que le toca a este material, ya lo tiene otro material cargado a mano. " +
                "No se guardó: volvé a guardar y el sistema le genera otro.");

        private static Problema MaterialNoEncontrado() =>
            Problema.NoEncontrado(CodigosDeDeposito.MaterialNoEncontrado, "No se encontró el material.");
    }
}
