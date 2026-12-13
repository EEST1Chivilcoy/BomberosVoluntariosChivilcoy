using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Security.Cryptography;
using FireForce.Client.Services;
using FireForce.Data;
using FireForce.Data.Models.Fichas;
using FireForce.Data.Models.Fichas.Componentes;
using FireForce.Data.Models.Usuarios;
using FireForce.Shared.Enums;
using FireForce.Shared.Enums.Personal.ComisionDirectiva;
using FireForce.Shared.Seguridad;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FireForce.Core.Services.Cuentas
{
    /// <inheritdoc cref="IUsuarioService"/>
    /// <remarks>
    /// Cada operación abre su propio scope de servicios, y con él su propio
    /// <see cref="BomberosDbContext"/> y su <see cref="UserManager{TUser}"/>. Este servicio se usa
    /// desde componentes Blazor, donde el contexto del circuito se comparte y no admite operaciones
    /// simultáneas.
    /// </remarks>
    public class UsuarioService : IUsuarioService
    {
        // Sin caracteres que se confunden al dictarlos o copiarlos a mano (0/o, 1/l/i).
        private const string AlfabetoDeContrasenaTemporal = "abcdefghjkmnpqrstuvwxyz23456789";

        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<UsuarioService> _logger;

        public UsuarioService(IServiceScopeFactory scopes, ILogger<UsuarioService> logger)
        {
            _scopes = scopes;
            _logger = logger;
        }

        // ---------------------------------------------------------------------
        //  Consultas
        // ---------------------------------------------------------------------

        public async Task<IReadOnlyList<UsuarioResumen>> ListarAsync(ClaimsPrincipal actor)
        {
            await using var scope = _scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<BomberosDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Usuario>>();

            if (!await EsAdministradorAsync(userManager, actor))
                return Array.Empty<UsuarioResumen>();

            var usuarios = await db.Users.AsNoTracking().OrderBy(u => u.Apellido).ThenBy(u => u.Nombre).ToListAsync();

            var roles = await (from ur in db.UserRoles
                               join r in db.Roles on ur.RoleId equals r.Id
                               select new { ur.UserId, r.Name }).ToListAsync();

            var conMicrosoft = (await db.UserLogins.Select(l => l.UserId).Distinct().ToListAsync()).ToHashSet();
            var fichas = await db.Fichas.AsNoTracking().Select(f => new { f.FichaId, f.UsuarioId, f.Tipo }).ToListAsync();
            var encargados = await FichasEncargadasAsync(db);

            return usuarios.Select(u =>
            {
                var rolesDelUsuario = roles.Where(r => r.UserId == u.Id).Select(r => r.Name!).OrderBy(r => r).ToList();
                var fichasDelUsuario = fichas.Where(f => f.UsuarioId == u.Id).ToList();

                return new UsuarioResumen(
                    u.Id, u.Documento, u.Nombre, u.Apellido,
                    fichasDelUsuario.Select(f => f.Tipo).OrderBy(t => t).ToList(),
                    rolesDelUsuario,
                    Acceso(u, conMicrosoft.Contains(u.Id), rolesDelUsuario, fichasDelUsuario.Any(f => encargados.Contains(f.FichaId))));
            }).ToList();
        }

        public async Task<UsuarioDetalle?> ObtenerAsync(ClaimsPrincipal actor, int usuarioId)
        {
            await using var scope = _scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<BomberosDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Usuario>>();

            if (!await EsAdministradorAsync(userManager, actor))
                return null;

            var usuario = await db.Users.AsNoTracking()
                .Include(u => u.Contacto)
                .FirstOrDefaultAsync(u => u.Id == usuarioId);

            if (usuario is null)
                return null;

            // Las fichas se piden aparte y sin su usuario (que ya está cargado): incluirlas desde
            // el usuario cerraría un ciclo, porque cada ficha trae siempre a su usuario.
            var fichas = await db.Fichas.AsNoTracking().IgnoreAutoIncludes()
                .Where(f => f.UsuarioId == usuarioId)
                .ToListAsync();

            // La foto se pide aparte y sin sus bytes: acá solo hace falta saber si existe.
            var fotoId = await db.ImagenesBomberos.Where(i => i.UsuarioId == usuarioId).Select(i => (int?)i.ImagenId).FirstOrDefaultAsync();
            var roles = (await userManager.GetRolesAsync(usuario)).OrderBy(r => r).ToList();
            var enlazado = await db.UserLogins.AnyAsync(l => l.UserId == usuarioId);
            var encargados = await FichasEncargadasAsync(db);

            var bombero = fichas.OfType<Bombero>().FirstOrDefault();
            var cobrador = fichas.OfType<Cobrador>().FirstOrDefault();
            var comision = fichas.OfType<ComisionDirectiva>().FirstOrDefault();

            return new UsuarioDetalle(
                usuario.Id,
                new DatosPersonales
                {
                    Nombre = usuario.Nombre,
                    Apellido = usuario.Apellido,
                    Documento = usuario.Documento,
                    Sexo = usuario.Sexo,
                    FechaNacimiento = usuario.FechaNacimiento,
                    LugarNacimiento = usuario.LugarNacimiento,
                    Direccion = usuario.Direccion,
                    GrupoSanguineo = usuario.GrupoSanguineo,
                    TelefonoCelular = usuario.Contacto?.TelefonoCel,
                    TelefonoLaboral = usuario.Contacto?.TelefonoLaboral,
                    CorreoDeContacto = usuario.Contacto?.Email,
                },
                fotoId is int id ? $"/api/Imagenes/{id}" : null,
                roles,
                Acceso(usuario, enlazado, roles, fichas.Any(f => encargados.Contains(f.FichaId))),
                bombero is null ? null : new DatosDeBombero
                {
                    FichaId = bombero.FichaId,
                    NumeroLegajo = bombero.NumeroLegajo,
                    Grado = bombero.Grado,
                    Dotacion = bombero.Dotacion,
                    Estado = bombero.Estado,
                    FechaAceptacion = bombero.FechaAceptacion,
                    Profesion = bombero.Profesion,
                    NivelEstudios = bombero.NivelEstudios,
                    NumeroIoma = bombero.NumeroIoma,
                    Altura = bombero.Altura,
                    Peso = bombero.Peso,
                    Chofer = bombero.Chofer,
                    VencimientoRegistro = bombero.VencimientoRegistro,
                    Observaciones = bombero.Observaciones,
                },
                cobrador is null ? null : new DatosDeCobrador
                {
                    FichaId = cobrador.FichaId,
                    Estado = cobrador.Estado,
                    ZonasAsignadas = cobrador.ZonasAsignadas,
                    FechaAceptacion = cobrador.FechaAceptacion,
                },
                comision is null ? null : new DatosDeComision
                {
                    FichaId = comision.FichaId,
                    Grado = comision.Grado,
                    Estado = comision.Estado,
                    FechaAceptacion = comision.FechaAceptacion,
                });
        }

        public async Task<int?> UsuarioDeLaFichaAsync(int fichaId)
        {
            await using var scope = _scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<BomberosDbContext>();

            return await db.Fichas.Where(f => f.FichaId == fichaId).Select(f => (int?)f.UsuarioId).FirstOrDefaultAsync();
        }

        // ---------------------------------------------------------------------
        //  Persona
        // ---------------------------------------------------------------------

        public async Task<ResultadoDeUsuarios> CrearAsync(ClaimsPrincipal actor, DatosPersonales datos)
        {
            await using var scope = _scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<BomberosDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Usuario>>();

            if (!await EsAdministradorAsync(userManager, actor))
                return SinPermiso;

            if (Validar(datos) is string error)
                return ResultadoDeUsuarios.Fallo(error);

            if (await db.Users.AnyAsync(u => u.Documento == datos.Documento))
                return ResultadoDeUsuarios.Fallo("Ya hay un usuario con ese documento.");

            var usuario = new Usuario { UserName = datos.Documento!.Value.ToString() };
            Aplicar(datos, usuario);

            // Nace sin contraseña y sin correo institucional: todavía no puede ingresar.
            var creado = await userManager.CreateAsync(usuario);
            if (!creado.Succeeded)
                return ResultadoDeUsuarios.Fallo(Errores(creado));

            _logger.LogInformation("El usuario {Actor} creó el usuario {UsuarioId}.", IdDe(actor), usuario.Id);
            return ResultadoDeUsuarios.Ok(usuario.Id);
        }

        public async Task<ResultadoDeUsuarios> ActualizarDatosPersonalesAsync(ClaimsPrincipal actor, int usuarioId, DatosPersonales datos)
        {
            await using var scope = _scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<BomberosDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Usuario>>();

            if (!await EsAdministradorAsync(userManager, actor))
                return SinPermiso;

            if (Validar(datos) is string error)
                return ResultadoDeUsuarios.Fallo(error);

            // Se carga con el contexto del UserManager para que Identity vea los mismos cambios.
            var usuario = await userManager.Users.Include(u => u.Contacto).FirstOrDefaultAsync(u => u.Id == usuarioId);
            if (usuario is null)
                return NoExiste;

            if (await db.Users.AnyAsync(u => u.Documento == datos.Documento && u.Id != usuarioId))
                return ResultadoDeUsuarios.Fallo("Ya hay otro usuario con ese documento.");

            var cambiaElDocumento = usuario.Documento != datos.Documento;
            Aplicar(datos, usuario);

            // El documento es con lo que la persona ingresa: el nombre de usuario lo acompaña.
            var guardado = cambiaElDocumento
                ? await userManager.SetUserNameAsync(usuario, usuario.Documento.ToString())
                : await userManager.UpdateAsync(usuario);

            return guardado.Succeeded ? ResultadoDeUsuarios.Ok(usuarioId) : ResultadoDeUsuarios.Fallo(Errores(guardado));
        }

        public async Task<ResultadoDeUsuarios> GuardarFotoAsync(ClaimsPrincipal actor, int usuarioId, string nombreImagen, string tipoImagen, string base64)
        {
            await using var scope = _scopes.CreateAsyncScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Usuario>>();

            if (!await EsAdministradorAsync(userManager, actor))
                return SinPermiso;

            if (tipoImagen is not ("image/jpeg" or "image/png"))
                return ResultadoDeUsuarios.Fallo("La foto tiene que ser JPG o PNG.");

            if (await userManager.FindByIdAsync(usuarioId.ToString()) is null)
                return NoExiste;

            await scope.ServiceProvider.GetRequiredService<IImagenService>()
                .GuardarFotoDeUsuarioAsync(usuarioId, nombreImagen, tipoImagen, base64);

            return ResultadoDeUsuarios.Ok(usuarioId);
        }

        // ---------------------------------------------------------------------
        //  Fichas
        // ---------------------------------------------------------------------

        public Task<ResultadoDeUsuarios> GuardarFichaDeBomberoAsync(ClaimsPrincipal actor, int usuarioId, DatosDeBombero datos) =>
            GuardarFichaAsync<Bombero>(actor, usuarioId, datos, async (db, ficha, fichas) =>
            {
                if (await db.Bomberos.AnyAsync(b => b.NumeroLegajo == datos.NumeroLegajo && b.FichaId != ficha.FichaId))
                    return "Ya hay otro bombero con ese número de legajo.";

                if (EstaEnActividad(datos.Estado!.Value) && fichas.OfType<ComisionDirectiva>().Any(c => c.Estado == EstadoComisionDirectiva.Activo))
                    return BomberoActivoEnComision;

                // El grado no se edita acá: la ficha nace con el más bajo y después cambia solo
                // con un ascenso, que queda registrado.
                if (ficha.FichaId == 0)
                    ficha.Grado = EscalafonJerarquico.Aspirante;

                ficha.NumeroLegajo = datos.NumeroLegajo!.Value;
                ficha.Dotacion = datos.Dotacion!.Value;
                ficha.Estado = datos.Estado.Value;
                ficha.FechaAceptacion = datos.FechaAceptacion;
                ficha.Profesion = Limpiar(datos.Profesion);
                ficha.NivelEstudios = Limpiar(datos.NivelEstudios);
                ficha.NumeroIoma = Limpiar(datos.NumeroIoma);
                ficha.Altura = datos.Altura;
                ficha.Peso = datos.Peso;
                ficha.Chofer = datos.Chofer;
                ficha.VencimientoRegistro = datos.Chofer ? datos.VencimientoRegistro : null;
                ficha.Observaciones = Limpiar(datos.Observaciones);
                return null;
            });

        public Task<ResultadoDeUsuarios> GuardarFichaDeCobradorAsync(ClaimsPrincipal actor, int usuarioId, DatosDeCobrador datos) =>
            GuardarFichaAsync<Cobrador>(actor, usuarioId, datos, (_, ficha, _) =>
            {
                ficha.Estado = datos.Estado!.Value;
                ficha.ZonasAsignadas = datos.ZonasAsignadas;
                ficha.FechaAceptacion = datos.FechaAceptacion;
                return Task.FromResult<string?>(null);
            });

        public Task<ResultadoDeUsuarios> GuardarFichaDeComisionAsync(ClaimsPrincipal actor, int usuarioId, DatosDeComision datos) =>
            GuardarFichaAsync<ComisionDirectiva>(actor, usuarioId, datos, (_, ficha, fichas) =>
            {
                if (datos.Estado == EstadoComisionDirectiva.Activo && fichas.OfType<Bombero>().Any(b => EstaEnActividad(b.Estado)))
                    return Task.FromResult<string?>(BomberoActivoEnComision);

                ficha.Grado = datos.Grado!.Value;
                ficha.Estado = datos.Estado!.Value;
                ficha.FechaAceptacion = datos.FechaAceptacion;
                return Task.FromResult<string?>(null);
            });

        /// <summary>
        /// Crea o modifica la ficha de un tipo. Una persona tiene a lo sumo una ficha de cada tipo,
        /// así que no hace falta el identificador: es "la ficha de bombero de este usuario".
        /// </summary>
        /// <param name="aplicar">
        /// Valida las reglas propias de la ficha y vuelca los datos. Devuelve el mensaje de error,
        /// o <c>null</c> si está todo bien. Recibe las demás fichas del usuario.
        /// </param>
        private async Task<ResultadoDeUsuarios> GuardarFichaAsync<TFicha>(
            ClaimsPrincipal actor, int usuarioId, object datos,
            Func<BomberosDbContext, TFicha, IReadOnlyList<Ficha>, Task<string?>> aplicar)
            where TFicha : Ficha, new()
        {
            await using var scope = _scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<BomberosDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Usuario>>();

            if (!await EsAdministradorAsync(userManager, actor))
                return SinPermiso;

            if (Validar(datos) is string invalido)
                return ResultadoDeUsuarios.Fallo(invalido);

            if (!await db.Users.AnyAsync(u => u.Id == usuarioId))
                return NoExiste;

            var fichas = await db.Fichas.IgnoreAutoIncludes().Where(f => f.UsuarioId == usuarioId).ToListAsync();
            var ficha = fichas.OfType<TFicha>().FirstOrDefault();
            var esNueva = ficha is null;

            ficha ??= new TFicha { UsuarioId = usuarioId };

            if (await aplicar(db, ficha, fichas) is string error)
                return ResultadoDeUsuarios.Fallo(error);

            if (esNueva)
                db.Fichas.Add(ficha);

            await db.SaveChangesAsync();

            // Ser encargado o dejar de estar activo cambia lo que la persona puede hacer.
            _logger.LogInformation("El usuario {Actor} {Accion} la ficha de {Tipo} del usuario {UsuarioId}.",
                IdDe(actor), esNueva ? "creó" : "modificó", typeof(TFicha).Name, usuarioId);

            return ResultadoDeUsuarios.Ok(ficha.FichaId);
        }

        // ---------------------------------------------------------------------
        //  Acceso
        // ---------------------------------------------------------------------

        public Task<ResultadoDeUsuarios> CambiarCorreoInstitucionalAsync(ClaimsPrincipal actor, int usuarioId, string? correo) =>
            SobreElUsuarioAsync(actor, usuarioId, async (userManager, usuario) =>
            {
                var nuevo = string.IsNullOrWhiteSpace(correo) ? null : CorreoInstitucional.Normalizar(correo);

                if (nuevo is not null && !nuevo.EndsWith(CorreoInstitucional.Dominio, StringComparison.Ordinal))
                    return ResultadoDeUsuarios.Fallo($"El correo institucional tiene que ser del dominio {CorreoInstitucional.Dominio}.");

                if (nuevo == usuario.CorreoInstitucional)
                    return ResultadoDeUsuarios.Ok(usuarioId);

                if (nuevo is not null && await userManager.Users.AnyAsync(u => u.CorreoInstitucional == nuevo && u.Id != usuarioId))
                    return ResultadoDeUsuarios.Fallo("Ese correo institucional ya está cargado en otro usuario.");

                usuario.CorreoInstitucional = nuevo;
                var guardado = await userManager.UpdateAsync(usuario);
                if (!guardado.Succeeded)
                    return ResultadoDeUsuarios.Fallo(Errores(guardado));

                // El enlace anterior era de la identidad que tenía el correo viejo: ya no vale.
                await QuitarEnlacesConMicrosoftAsync(userManager, usuario);

                _logger.LogInformation("El usuario {Actor} cambió el correo institucional del usuario {UsuarioId}.", IdDe(actor), usuarioId);
                return ResultadoDeUsuarios.Ok(usuarioId);
            });

        public Task<ResultadoDeUsuarios> DesenlazarMicrosoftAsync(ClaimsPrincipal actor, int usuarioId) =>
            SobreElUsuarioAsync(actor, usuarioId, async (userManager, usuario) =>
            {
                await QuitarEnlacesConMicrosoftAsync(userManager, usuario);
                _logger.LogInformation("El usuario {Actor} desenlazó de Microsoft al usuario {UsuarioId}.", IdDe(actor), usuarioId);
                return ResultadoDeUsuarios.Ok(usuarioId);
            });

        public Task<ResultadoDeUsuarios> RestablecerContrasenaAsync(ClaimsPrincipal actor, int usuarioId) =>
            SobreElUsuarioAsync(actor, usuarioId, async (userManager, usuario) =>
            {
                var temporal = GenerarContrasenaTemporal();

                var resultado = await userManager.HasPasswordAsync(usuario)
                    ? await userManager.ResetPasswordAsync(usuario, await userManager.GeneratePasswordResetTokenAsync(usuario), temporal)
                    : await userManager.AddPasswordAsync(usuario, temporal);

                if (!resultado.Succeeded)
                    return ResultadoDeUsuarios.Fallo(Errores(resultado));

                usuario.DebeCambiarContrasena = true;
                await userManager.UpdateAsync(usuario);
                await userManager.ResetAccessFailedCountAsync(usuario);

                _logger.LogInformation("El usuario {Actor} restableció la contraseña del usuario {UsuarioId}.", IdDe(actor), usuarioId);
                return ResultadoDeUsuarios.Ok(usuarioId, temporal);
            });

        public Task<ResultadoDeUsuarios> QuitarSegundoFactorAsync(ClaimsPrincipal actor, int usuarioId) =>
            SobreElUsuarioAsync(actor, usuarioId, async (userManager, usuario) =>
            {
                await userManager.SetTwoFactorEnabledAsync(usuario, false);
                await userManager.ResetAuthenticatorKeyAsync(usuario);
                await userManager.GenerateNewTwoFactorRecoveryCodesAsync(usuario, 0);

                // Olvida los dispositivos recordados e invalida la cookie de sesión (ver la nota
                // sobre sesiones abiertas en CambiarHabilitacionAsync).
                await userManager.UpdateSecurityStampAsync(usuario);

                _logger.LogInformation("El usuario {Actor} quitó el segundo factor del usuario {UsuarioId}.", IdDe(actor), usuarioId);
                return ResultadoDeUsuarios.Ok(usuarioId);
            });

        public Task<ResultadoDeUsuarios> DesbloquearAsync(ClaimsPrincipal actor, int usuarioId) =>
            SobreElUsuarioAsync(actor, usuarioId, async (userManager, usuario) =>
            {
                // Desbloquear es para quien se equivocó de contraseña varias veces. Un usuario
                // deshabilitado se rehabilita con su propia operación.
                if (EstaDeshabilitado(usuario))
                    return ResultadoDeUsuarios.Fallo("El usuario está deshabilitado: hay que habilitarlo.");

                await userManager.SetLockoutEndDateAsync(usuario, null);
                await userManager.ResetAccessFailedCountAsync(usuario);
                return ResultadoDeUsuarios.Ok(usuarioId);
            });

        public Task<ResultadoDeUsuarios> CambiarHabilitacionAsync(ClaimsPrincipal actor, int usuarioId, bool habilitado) =>
            SobreElUsuarioAsync(actor, usuarioId, async (userManager, usuario) =>
            {
                if (!habilitado && IdDe(actor) == usuarioId.ToString())
                    return ResultadoDeUsuarios.Fallo("No podés deshabilitar tu propio usuario.");

                // Se usa el bloqueo de Identity sin vencimiento: todas las formas de ingresar lo respetan.
                await userManager.SetLockoutEnabledAsync(usuario, true);
                await userManager.SetLockoutEndDateAsync(usuario, habilitado ? null : DateTimeOffset.MaxValue);
                await userManager.ResetAccessFailedCountAsync(usuario);

                // Cambiar el sello invalida la cookie de sesión, pero no al instante: Identity lo
                // revisa cada 30 minutos, y una pestaña de Blazor ya abierta sigue funcionando
                // hasta que se cierra o se recarga, porque el circuito conserva la identidad con la
                // que se abrió. Lo que es inmediato es que no puede volver a ingresar. Cortar
                // también las pestañas abiertas (revalidar la identidad del circuito) quedó para
                // otra etapa.
                if (!habilitado)
                    await userManager.UpdateSecurityStampAsync(usuario);

                _logger.LogInformation("El usuario {Actor} {Accion} al usuario {UsuarioId}.",
                    IdDe(actor), habilitado ? "habilitó" : "deshabilitó", usuarioId);
                return ResultadoDeUsuarios.Ok(usuarioId);
            });

        public Task<ResultadoDeUsuarios> CambiarRolesAsync(ClaimsPrincipal actor, int usuarioId, IReadOnlyCollection<string> roles) =>
            SobreElUsuarioAsync(actor, usuarioId, async (userManager, usuario) =>
            {
                var pedidos = roles.Select(r => r.ToLowerInvariant()).Distinct().ToList();
                if (pedidos.Any(r => !RolesDeCuenta.Administrativos.Contains(r)))
                    return ResultadoDeUsuarios.Fallo("Alguno de los roles no existe.");

                // Nadie se quita a sí mismo el rol de administrador: evita quedarse sin ninguno por error.
                if (IdDe(actor) == usuarioId.ToString() && !pedidos.Contains(RolesDeCuenta.Administrador))
                    return ResultadoDeUsuarios.Fallo("No podés quitarte a vos mismo el rol de administrador.");

                var actuales = await userManager.GetRolesAsync(usuario);

                var aAgregar = pedidos.Except(actuales, StringComparer.OrdinalIgnoreCase).ToList();
                if (aAgregar.Count > 0)
                    await userManager.AddToRolesAsync(usuario, aAgregar);

                var aQuitar = actuales.Except(pedidos, StringComparer.OrdinalIgnoreCase).ToList();
                if (aQuitar.Count > 0)
                    await userManager.RemoveFromRolesAsync(usuario, aQuitar);

                // Los roles viajan en la sesión: se invalida la cookie para que el cambio valga
                // desde el próximo ingreso. Una pestaña ya abierta conserva los roles anteriores;
                // por eso las operaciones delicadas comprueban el rol en la base.
                await userManager.UpdateSecurityStampAsync(usuario);

                _logger.LogInformation("El usuario {Actor} dejó al usuario {UsuarioId} con los roles [{Roles}].",
                    IdDe(actor), usuarioId, string.Join(", ", pedidos));
                return ResultadoDeUsuarios.Ok(usuarioId);
            });

        // ---------------------------------------------------------------------
        //  Apoyo
        // ---------------------------------------------------------------------

        private static readonly ResultadoDeUsuarios SinPermiso = ResultadoDeUsuarios.Fallo("Solo un administrador puede gestionar usuarios.");
        private static readonly ResultadoDeUsuarios NoExiste = ResultadoDeUsuarios.Fallo("El usuario no existe.");

        private const string BomberoActivoEnComision =
            "Un bombero en actividad no puede integrar la comisión directiva. Primero hay que darlo de baja como bombero.";

        /// <summary>
        /// Ejecuta una operación de acceso sobre un usuario, después de comprobar que quien la
        /// pide es administrador y que el usuario existe.
        /// </summary>
        private async Task<ResultadoDeUsuarios> SobreElUsuarioAsync(
            ClaimsPrincipal actor, int usuarioId, Func<UserManager<Usuario>, Usuario, Task<ResultadoDeUsuarios>> operacion)
        {
            await using var scope = _scopes.CreateAsyncScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Usuario>>();

            if (!await EsAdministradorAsync(userManager, actor))
                return SinPermiso;

            var usuario = await userManager.FindByIdAsync(usuarioId.ToString());
            return usuario is null ? NoExiste : await operacion(userManager, usuario);
        }

        /// <summary>
        /// Indica si quien pide la operación es administrador <b>ahora</b>, según la base.
        /// </summary>
        /// <remarks>
        /// No se usan los roles de la sesión: en Blazor Server la pantalla conserva la identidad
        /// con la que se abrió, así que a quien le quitaron el rol lo seguiría teniendo en una
        /// pestaña abierta. Se valida acá, donde se administran los usuarios, en lugar de
        /// revalidar la sesión en cada consulta del sistema.
        /// </remarks>
        private static async Task<bool> EsAdministradorAsync(UserManager<Usuario> userManager, ClaimsPrincipal actor)
        {
            var id = IdDe(actor);
            var usuario = id is null ? null : await userManager.FindByIdAsync(id);

            return usuario is not null
                && !await userManager.IsLockedOutAsync(usuario)
                && await userManager.IsInRoleAsync(usuario, RolesDeCuenta.Administrador);
        }

        /// <summary>Valida un modelo con sus anotaciones. Devuelve los mensajes, o <c>null</c> si es válido.</summary>
        private static string? Validar(object modelo)
        {
            var errores = new List<ValidationResult>();
            return Validator.TryValidateObject(modelo, new ValidationContext(modelo), errores, validateAllProperties: true)
                ? null
                : string.Join(" ", errores.Select(e => e.ErrorMessage));
        }

        private static void Aplicar(DatosPersonales datos, Usuario usuario)
        {
            usuario.Nombre = datos.Nombre.Trim();
            usuario.Apellido = datos.Apellido.Trim();
            usuario.Documento = datos.Documento!.Value;
            usuario.Sexo = datos.Sexo;
            usuario.FechaNacimiento = datos.FechaNacimiento?.Date;
            usuario.LugarNacimiento = Limpiar(datos.LugarNacimiento);
            usuario.Direccion = Limpiar(datos.Direccion);
            usuario.GrupoSanguineo = datos.GrupoSanguineo;

            var celular = Limpiar(datos.TelefonoCelular);
            var laboral = Limpiar(datos.TelefonoLaboral);
            var correo = Limpiar(datos.CorreoDeContacto);

            if (usuario.Contacto is null && celular is null && laboral is null && correo is null)
                return;

            usuario.Contacto ??= new Contacto();
            usuario.Contacto.TelefonoCel = celular;
            usuario.Contacto.TelefonoLaboral = laboral;
            usuario.Contacto.Email = correo;
        }

        private static EstadoDeAcceso Acceso(Usuario usuario, bool enlazadoConMicrosoft, IReadOnlyCollection<string> roles, bool esEncargado)
        {
            var deshabilitado = EstaDeshabilitado(usuario);

            return new EstadoDeAcceso(
                usuario.CorreoInstitucional,
                enlazadoConMicrosoft,
                TieneContrasena: usuario.PasswordHash is not null,
                usuario.DebeCambiarContrasena,
                TieneSegundoFactor: usuario.TwoFactorEnabled,
                Bloqueado: !deshabilitado && usuario.LockoutEnd > DateTimeOffset.UtcNow,
                deshabilitado,
                EsAdministrativo: esEncargado || roles.Any(r => RolesDeCuenta.Administrativos.Contains(r, StringComparer.OrdinalIgnoreCase)));
        }

        /// <summary>Deshabilitado = bloqueado sin vencimiento, a diferencia del bloqueo por intentos fallidos.</summary>
        private static bool EstaDeshabilitado(Usuario usuario) => usuario.EstaDeshabilitado;

        private static bool EstaEnActividad(EstadoBombero estado) =>
            estado is not (EstadoBombero.Baja or EstadoBombero.BajaPorFallecimiento);

        /// <summary>Fichas que son encargadas de una dependencia o de un móvil.</summary>
        private static async Task<HashSet<int>> FichasEncargadasAsync(BomberosDbContext db) =>
            (await db.Dependencias.Select(d => d.EncargadoId).ToListAsync())
                .Concat(await db.VehiculoSalidas.Where(v => v.EncargadoId != null).Select(v => v.EncargadoId!.Value).ToListAsync())
                .ToHashSet();

        private static async Task QuitarEnlacesConMicrosoftAsync(UserManager<Usuario> userManager, Usuario usuario)
        {
            foreach (var enlace in (await userManager.GetLoginsAsync(usuario)).Where(l => l.LoginProvider == CuentaService.ProveedorMicrosoft))
                await userManager.RemoveLoginAsync(usuario, enlace.LoginProvider, enlace.ProviderKey);
        }

        /// <summary>Genera una contraseña del estilo <c>k7mq-x2hp-9wtn</c>: fácil de dictar y de tipear.</summary>
        private static string GenerarContrasenaTemporal()
        {
            var grupos = Enumerable.Range(0, 3).Select(_ =>
                new string(Enumerable.Range(0, 4)
                    .Select(_ => AlfabetoDeContrasenaTemporal[RandomNumberGenerator.GetInt32(AlfabetoDeContrasenaTemporal.Length)])
                    .ToArray()));

            return string.Join('-', grupos);
        }

        private static string? Limpiar(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();

        private static string? IdDe(ClaimsPrincipal actor) => actor.FindFirstValue(ClaimTypes.NameIdentifier);

        private static string Errores(IdentityResult resultado) =>
            string.Join(" ", resultado.Errors.Select(e => e.Description));
    }
}
