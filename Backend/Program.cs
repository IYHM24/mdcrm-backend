using EntityF;
using Microsoft.EntityFrameworkCore;
using Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Backend.Data;
using Backend.Middlewares;
using Backend.Services;
using Backend.Logging;
using Backend.Filtros;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

// Configure Winston Logger FIRST (antes que otros servicios)
builder.Services.AddWinstonLogger(options =>
{
    options.LogLevel = builder.Environment.IsDevelopment() ? WinstonLogLevel.Debug : WinstonLogLevel.Info;
    options.UseConsoleColors = true;
    options.UseIcons = true;
    options.UseJsonFormat = false; // En desarrollo usar formato legible
    options.ServiceName = "MDCRM-Backend";
    options.LogFilePath = builder.Environment.IsDevelopment() ? null : "logs/app.log";
    options.HandleExceptions = true;
    options.HandleRejections = true;
    options.SuppressMicrosoftLogs = true; // Evitar duplicación en desarrollo
});

// Configurar el logging nativo de ASP.NET Core - SUPRIMIR TODO
builder.Logging.ClearProviders();

if (builder.Environment.IsDevelopment())
{
    // En desarrollo: SOLO Winston, sin logs de Microsoft/EF Core
    builder.Logging.SetMinimumLevel(LogLevel.None); // Desactivar completamente
    
    // Filtros específicos para suprimir categorías ruidosas
    builder.Logging.AddFilter("Microsoft", LogLevel.None);
    builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.None);
    builder.Logging.AddFilter("Microsoft.EntityFrameworkCore.Database.Command", LogLevel.None);
    builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.None);
    builder.Logging.AddFilter("System", LogLevel.None);
}
else
{
    // En producción: Solo errores críticos
    builder.Logging.SetMinimumLevel(LogLevel.Critical);
    builder.Logging.AddFilter("Microsoft", LogLevel.Critical);
    builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Critical);
    builder.Logging.AddFilter("System", LogLevel.Critical);
}

// Add services to the container.
builder.Services.AddControllers(options =>
{
    // Agregar el filtro ResponseWrapper globalmente
    options.Filters.Add<ResponseWrapper>();
});

// Configure OpenAPI (native .NET implementation)
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddOpenApi();
}

// Register DbContext for PostgreSQL (connection string in appsettings.json)
builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"));
    
    // Desactivar logging de comandos SQL en consola
    options.EnableSensitiveDataLogging(false);
    options.EnableDetailedErrors(false);
    
    // En desarrollo, solo log a Warning level (sin comandos SQL)
    if (builder.Environment.IsDevelopment())
    {
        options.LogTo(message => { }, LogLevel.Warning);
    }
});

// Configure Identity
builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
{
    // Configuración de contraseñas
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 6;
    
    // Configuración de usuarios
    options.User.RequireUniqueEmail = true;
    
    // Configuración de bloqueo de cuenta
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.MaxFailedAccessAttempts = 5;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

// Configure JWT Authentication
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var secretKey = jwtSettings["SecretKey"] ?? throw new InvalidOperationException("JWT SecretKey not configured");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidAudience = jwtSettings["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
        ClockSkew = TimeSpan.Zero // No tolerancia de tiempo adicional
    };

    // Configuración para logging de eventos JWT
    options.Events = new JwtBearerEvents
    {
        OnAuthenticationFailed = context =>
        {
            var winstonLogger = context.HttpContext.RequestServices.GetService<IWinstonLogger>();
            if (winstonLogger != null)
            {
                winstonLogger.LogSecurityEvent("JWT_AUTH_FAILED", context.Exception.Message, context.HttpContext);
            }
            return Task.CompletedTask;
        },
        OnTokenValidated = context =>
        {
            var winstonLogger = context.HttpContext.RequestServices.GetService<IWinstonLogger>();
            if (winstonLogger != null)
            {
                var userId = context.Principal?.FindFirst("sub")?.Value ?? 
                            context.Principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "Unknown";
                winstonLogger.LogUserAction("JWT Token validated", userId);
            }
            return Task.CompletedTask;
        },
        OnMessageReceived = context =>
        {
            // Permitir token en query string para casos especiales como SignalR
            var token = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            
            if (!string.IsNullOrEmpty(token) && path.StartsWithSegments("/hubs"))
            {
                context.Token = token;
            }
            
            return Task.CompletedTask;
        }
    };
});

// Registrar servicios
builder.Services.AddHttpContextAccessor(); // Necesario para Winston Logger
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddHostedService<SecurityCleanupService>();

// Configure Authorization
builder.Services.AddAuthorization(options =>
{
    // Políticas personalizadas
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
    options.AddPolicy("SupervisorOrAdmin", policy => policy.RequireRole("Admin", "Supervisor"));
    options.AddPolicy("AnalystOrAbove", policy => policy.RequireRole("Admin", "Supervisor", "Analista"));
});

// Configurar CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins(
            "http://localhost:3000",
            "https://localhost:3001",
            "http://localhost:5117",
            "34.201.224.242",
            "https://editor.swagger.io"
         ) // Agregar HTTP local
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

var app = builder.Build();

// Inicializar datos de roles y usuario admin
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var winstonLogger = services.GetService<IWinstonLogger>();
    
    try
    {
        /////////////////////////////////////////////////////////////////////
        // Logo Ancom
        /////////////////////////////////////////////////////////////////////

        winstonLogger?.Info(@"

           █████╗ ███╗   ██╗ ██████╗ ██████╗ ███╗   ███╗
          ██╔══██╗████╗  ██║██╔════╝██╔═══██╗████╗ ████║
          ███████║██╔██╗ ██║██║     ██║   ██║██╔████╔██║
          ██╔══██║██║╚██╗██║██║     ██║   ██║██║╚██╔╝██║
          ██║  ██║██║ ╚████║╚██████╗╚██████╔╝██║ ╚═╝ ██║
          ╚═╝  ╚═╝╚═╝  ╚═══╝ ╚═════╝ ╚═════╝ ╚═╝     ╚═╝

        ");

        /////////////////////////////////////////////////////////////////////
        winstonLogger?.Info("🚀 Inicializando datos del aplicativo...");
        
        var roleManager = services.GetRequiredService<RoleManager<ApplicationRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        await SeedData.InitializeAsync(roleManager, userManager);
        
        winstonLogger?.Info("✅ Application data initialized successfully");
    }
    catch (Exception ex)
    {
        winstonLogger?.Error("❌ Error initializing application data", ex);
        
        // También log crítico para que aparezca en todos lados en caso de fallo grave
        var criticalLogger = services.GetRequiredService<ILogger<Program>>();
        criticalLogger.LogCritical(ex, "Failed to initialize application data");
    }
}

// Configure the HTTP request pipeline.
var appLogger = app.Services.GetService<IWinstonLogger>();
appLogger?.Info("🔧 Configuring HTTP request pipeline...");

// Configure OpenAPI (solo en desarrollo)
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi(); // Mapea el endpoint /openapi/v1.json
    
    appLogger?.Info("📋 OpenAPI specification available at /openapi/v1.json");
    appLogger?.Info("📚 You can use tools like Swagger UI, Redoc, or Scalar to view the documentation");
}

// En desarrollo, permitir HTTP y HTTPS
if (app.Environment.IsDevelopment())
{
    // No forzar HTTPS redirection en desarrollo
    appLogger?.Info("⚠️ Development mode: HTTP redirection disabled for easier testing");
}
else
{
    app.UseHttpsRedirection();
    appLogger?.Info("🔒 HTTPS redirection enabled for production");
}

// Usar CORS
app.UseCors("AllowFrontend");
appLogger?.Info("🌐 CORS configured for frontend origins");

// Servir archivos estáticos 
app.UseStaticFiles();

// *** MIDDLEWARE DE LOGGING DE SEGURIDAD CON PROTECCIÓN BRUTE FORCE ***
// Debe ir ANTES de Authentication/Authorization para capturar todos los requests
app.UseSecurityLogging();
appLogger?.Info("🛡️ Security logging middleware configured");

// Añadir middleware de autenticación y autorización (orden importante)
app.UseAuthentication(); // DEBE ir antes que UseAuthorization
app.UseAuthorization();
appLogger?.Info("🔐 Authentication and authorization configured");

app.MapControllers();
appLogger?.Info("🎯 Controllers mapped");

appLogger?.Info("✨ Application startup complete! Ready to serve requests.");

if (app.Environment.IsDevelopment())
{
    var urls = app.Urls.Any() ? app.Urls : new[] { "http://localhost:5117", "https://localhost:5118" };
    var httpUrl = urls.FirstOrDefault(u => u.StartsWith("http:")) ?? "http://localhost:5117";
    var httpsUrl = urls.FirstOrDefault(u => u.StartsWith("https:")) ?? "https://localhost:5118";
    
    appLogger?.Info("🌐 Available endpoints:");
    appLogger?.Info($"   HTTP:  {httpUrl}/openapi/v1.json");
    appLogger?.Info($"   HTTPS: {httpsUrl}/openapi/v1.json");
    
    appLogger?.Info("💡 To view documentation, use:");
    appLogger?.Info("   - Swagger UI: https://editor.swagger.io/ (paste the OpenAPI JSON URL)");
    appLogger?.Info("   - Redoc: https://redocly.github.io/redoc/ (paste the OpenAPI JSON URL)");
    appLogger?.Info("   - Scalar: https://scalar.com/swagger-editor (paste the OpenAPI JSON URL)");
    
    appLogger?.Info("📍 Recommended for testing (no SSL issues):");
    appLogger?.Info($"   {httpUrl}/openapi/v1.json");
    
    // Log de credenciales por defecto para testing
    appLogger?.Info("🔑 Default test credentials:");
    appLogger?.Info("   Email: admin@mdcrm.com");
    appLogger?.Info("   Password: Admin123!");
}

app.Run();
