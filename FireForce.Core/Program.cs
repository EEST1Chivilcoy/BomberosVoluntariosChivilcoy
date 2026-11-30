using AntDesign;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.Identity.Web;
using Microsoft.Identity.Web.UI;
using System.Globalization;
using System.Security.Claims;
using FireForce.Core.Services;
using FireForce.Core.Services.Cuentas;
using FireForce.Data.Models.Usuarios;
using FireForce.Client.Services;
using FireForce.Shared.Services;
using FireForce.Data;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration["ConnectionString"];
var serverVersion = ServerVersion.AutoDetect(connectionString);

builder.Services.AddDbContextFactory<BomberosDbContext>(dbContextOptions =>
{
    dbContextOptions
        .UseMySql(connectionString, serverVersion)
        .LogTo(Console.WriteLine, LogLevel.Information)
        .EnableDetailedErrors();

    // Los valores de los parámetros solo se escriben en el log en desarrollo. Con las cuentas en
    // la base, en producción eso volcaría al log DNIs y hashes de contraseñas.
    if (builder.Environment.IsDevelopment())
        dbContextOptions.EnableSensitiveDataLogging();
});

// Agregar cache distribuido ANTES de la autenticación
builder.Services.AddDistributedMemoryCache();

// ───────────────────────────── Autenticación ─────────────────────────────
// ASP.NET Core Identity es el dueño de las cuentas, los roles y la sesión. Hay dos formas de
// demostrar quién sos, y las dos terminan en la misma cuenta y en la misma cookie:
//   1. DNI y contraseña (Identity).
//   2. "Ingresar con Microsoft": Entra ID como proveedor externo, enlazado a la cuenta.
// La pantalla de ingreso y sus reglas están en Pages/Cuenta y Services/Cuentas.
builder.Services
    .AddIdentity<Usuario, IdentityRole<int>>(options =>
    {
        // El largo pesa más que la variedad de caracteres: 8 como mínimo, sin exigir mayúsculas
        // ni símbolos. Lo que no puede ser está en ValidadorDeContrasena.
        options.Password.RequiredLength = 8;
        options.Password.RequiredUniqueChars = 4;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;

        // El DNI no es secreto, así que el bloqueo es lo que frena a quien prueba contraseñas.
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);

        // No todos tienen correo: la cuenta se identifica por el nombre de usuario (el DNI).
        options.User.RequireUniqueEmail = false;

        // MySQL limita el largo de las claves compuestas; sin esto falla la creación de índices.
        options.Stores.MaxLengthForKeys = 128;
    })
    .AddEntityFrameworkStores<BomberosDbContext>()
    .AddClaimsPrincipalFactory<FabricaDeClaimsDeUsuario>()
    .AddPasswordValidator<ValidadorDeContrasena>()
    .AddErrorDescriber<ErroresDeIdentityEnEspanol>()
    .AddDefaultTokenProviders();

builder.Services.AddScoped<ICuentaService, CuentaService>();
builder.Services.AddScoped<FlujoDeIngreso>();
builder.Services.AddSingleton<IGestionDeCuentas, GestionDeCuentas>();

// Entra ID solo autentica: deja la identidad en la cookie externa de Identity y la página
// Cuenta/RetornoMicrosoft decide a qué cuenta corresponde. Ya no se piden tokens para Graph.
builder.Services.AddAuthentication()
    .AddMicrosoftIdentityWebApp(options =>
    {
        builder.Configuration.Bind("AzureAd", options);
        options.SignInScheme = IdentityConstants.ExternalScheme;

        // Esto es obligatorio para que funcionen los Roles de Aplicación.
        // Le dice a .NET que busque el array "roles" en el token JSON.
        options.TokenValidationParameters.RoleClaimType = ClaimTypes.Role;

        options.Events = new OpenIdConnectEvents
        {
            OnRemoteFailure = context =>
            {
                context.HandleResponse();
                context.Response.Redirect("/cuenta/ingresar?error=" + ErroresDeIngreso.MicrosoftFallo);
                return Task.CompletedTask;
            }
        };
    }, cookieScheme: null);

// Permite trabajar sin iniciar sesión (ver appsettings.Development.json).
// Con la bandera en true se autentica automáticamente un usuario ficticio con todos los roles,
// así que [Authorize], AuthorizeView y las políticas siguen funcionando igual.
// Doble llave: además de la bandera, el entorno tiene que ser Development. Así una variable de
// configuración mal cargada en la Web App no puede dejar la app productiva abierta a cualquiera.
var autenticacionDeshabilitada = builder.Environment.IsDevelopment()
    && builder.Configuration.GetValue<bool>("Autenticacion:Deshabilitada");

if (autenticacionDeshabilitada)
{
    // Va después de AddIdentity para pisar los esquemas por defecto que este configura.
    builder.Services
        .AddAuthentication(options =>
        {
            options.DefaultScheme = DesarrolloAuthenticationHandler.Esquema;
            options.DefaultAuthenticateScheme = DesarrolloAuthenticationHandler.Esquema;
            options.DefaultChallengeScheme = DesarrolloAuthenticationHandler.Esquema;
        })
        .AddScheme<AuthenticationSchemeOptions, DesarrolloAuthenticationHandler>(
            DesarrolloAuthenticationHandler.Esquema, _ => { });

    Console.WriteLine("⚠️  Inicio de sesión DESHABILITADO: se usa un usuario de desarrollo con todos los roles.");
}

// Configuración de cookies para Azure Web Apps
builder.Services.Configure<CookiePolicyOptions>(options =>
{
    options.CheckConsentNeeded = context => false; // Deshabilitar en Azure
    options.MinimumSameSitePolicy = SameSiteMode.Unspecified;
    options.HandleSameSiteCookieCompatibility();
});

// Cookie de sesión de Identity
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/cuenta/ingresar";
    options.LogoutPath = "/cuenta/salir";
    options.AccessDeniedPath = "/cuenta/ingresar";
    options.ReturnUrlParameter = "returnUrl";

    // La sesión dura una guardia larga y se renueva mientras se use el sistema.
    options.ExpireTimeSpan = TimeSpan.FromHours(12);
    options.SlidingExpiration = true;

    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// "No volver a pedir el código en este dispositivo": dura 30 días.
builder.Services.Configure<Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationOptions>(
    IdentityConstants.TwoFactorRememberMeScheme,
    options => options.ExpireTimeSpan = TimeSpan.FromDays(30));

builder.Services.AddControllersWithViews();

builder.Services.AddAuthorization(options =>
{
    // Remover FallbackPolicy para permitir páginas públicas con [AllowAnonymous]
    // options.FallbackPolicy = options.DefaultPolicy;

    // Definir políticas personalizadas
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireRole("administrador"));

    options.AddPolicy("SecretariaOrAdmin", policy =>
        policy.RequireRole("secretaria", "administrador"));
});

// Add services to the container.
builder.Services.AddRazorPages();

// CRÍTICO: Agregar HttpContextAccessor ANTES de Blazor
builder.Services.AddHttpContextAccessor();

builder.Services.AddServerSideBlazor()
    .AddMicrosoftIdentityConsentHandler()
    .AddCircuitOptions(options =>
    {
        options.DetailedErrors = true;
        // Aumentar timeout para Azure
        options.DisconnectedCircuitMaxRetained = 100;
        options.DisconnectedCircuitRetentionPeriod = TimeSpan.FromMinutes(3);
    });

// Habilitar HttpContext en circuitos de Blazor
builder.Services.AddScoped<CircuitHandler, CircuitHandlerService>();
builder.Services.AddAntDesign();
builder.Services.AddHostedService<InitData>();

// Servicios Scoped
builder.Services.AddScoped<IBomberoService, BomberoService>();
builder.Services.AddScoped<IComisionDirectivaService, ComisionDirectivaService>();
builder.Services.AddScoped<ICobradorService, CobradorService>();
builder.Services.AddScoped<IBrigadaService, BrigadaService>();
builder.Services.AddScoped<IDepositoService, DepositoService>();
builder.Services.AddScoped<IEquipoAutonomoService, EquipoAutonomoService>();
builder.Services.AddScoped<IMovimientoEquipoAutonomoService, MovimientoEquipoAutonomoService>();
builder.Services.AddScoped<ISalidaService, SalidaService>();
builder.Services.AddScoped<IDependenciaService, DependenciaService>();
builder.Services.AddScoped<ILicenciaService, LicenciaService>();
builder.Services.AddScoped<IVehiculoSalidaService, VehiculoSalidaService>();
builder.Services.AddScoped<IFuerzaIntervinienteService, FuerzaIntervinienteService>();
builder.Services.AddScoped<IHistorialSocioService, HistorialSocioService>();
builder.Services.AddScoped<ISocioService, SocioService>();
// El sistema ya no consulta Microsoft Graph: las altas de personal son manuales.
// PENDIENTE: los formularios de alta todavía usan esta interfaz heredada (ver IEntraIDService).
builder.Services.AddScoped<IEntraIDService, EntraIDServiceDeshabilitado>();
builder.Services.AddScoped<IUsuarioActual, UsuarioActual>();
builder.Services.AddScoped<IParteVehiculoService, ParteVehiculoService>();
builder.Services.AddScoped<IPagoService, PagoService>();
builder.Services.AddScoped<ISaldoSocioService, SaldoSocioService>();
builder.Services.AddScoped<IImagenService, ImagenService>();
builder.Services.AddSingleton<IVersionadorEstaticos, VersionadorEstaticos>();

// Configuración de Nominatim (externalizada para poder cambiar de proveedor)
builder.Services.Configure<NominatimSettings>(
    builder.Configuration.GetSection(NominatimSettings.SectionName));

// Servicios de Nominatim
builder.Services.AddSingleton<INominatimCacheService, NominatimCacheService>();
builder.Services.AddHttpClient<INominatimService, NominatimService>();

// Configurar la localización
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");

builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    var supportedCultures = new List<CultureInfo>
    {
        new CultureInfo("es-AR")
    };

    options.DefaultRequestCulture = new RequestCulture("es-AR");
    options.SupportedCultures = supportedCultures;
    options.SupportedUICultures = supportedCultures;
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}
else
{
    app.UseDeveloperExceptionPage();
}

// Localizacion AntDesign
LocaleProvider.SetLocale("es-Es");

app.UseHttpsRedirection();
app.UseStaticFiles();

// IMPORTANTE: El orden de estos middleware es crítico
app.UseCookiePolicy();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// Añadir el middleware de localización
var localizationOptions = app.Services.GetService<IOptions<RequestLocalizationOptions>>()?.Value;

if (localizationOptions != null)
{
    app.UseRequestLocalization(localizationOptions);
}
else
{
    Console.WriteLine("Error: RequestLocalizationOptions no está configurado correctamente.");
}

app.MapControllers();
app.MapBlazorHub();
app.MapRazorPages();
app.MapFallbackToPage("/_Host");

app.Run();