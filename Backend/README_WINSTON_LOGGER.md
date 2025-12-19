# ?? Winston Logger System para .NET

Sistema de logging avanzado inspirado en Winston de Node.js para aplicaciones ASP.NET Core, con soporte para colores, iconos, diferentes niveles de log y logging contextual.

## ? Características

- ?? **Logs con colores** en consola (similar a Winston de Node.js)
- ?? **Iconos Unicode** para identificación visual rápida
- ?? **Logging contextual** con correlation IDs, usuario, IP, etc.
- ?? **Múltiples niveles** de log (Error, Warn, Info, Http, Verbose, Debug, Silly)
- ?? **Logging de seguridad** integrado
- ? **Monitoreo de performance** automático
- ?? **Formato JSON** opcional para producción
- ?? **Extensions** específicas para diferentes tipos de eventos

## ?? Niveles de Log

| Nivel | Prioridad | Icono | Color | Uso |
|-------|-----------|--------|-------|-----|
| Error | 0 | ? | Rojo | Errores críticos |
| Warn | 1 | ?? | Amarillo | Advertencias |
| Info | 2 | ?? | Verde | Información general |
| Http | 3 | ?? | Magenta | Requests HTTP |
| Verbose | 4 | ?? | Cian | Información detallada |
| Debug | 5 | ?? | Azul | Debugging |
| Silly | 6 | ?? | Gris | Muy detallado |

## ?? Configuración

### 1. En Program.cs

```csharp
using Backend.Logging;

// Configurar Winston Logger
builder.Services.AddWinstonLogger(options =>
{
    options.LogLevel = builder.Environment.IsDevelopment() ? WinstonLogLevel.Debug : WinstonLogLevel.Info;
    options.UseConsoleColors = true;
    options.UseIcons = true;
    options.UseJsonFormat = false; // En desarrollo usar formato legible
    options.ServiceName = "Mi-Aplicacion";
    options.LogFilePath = builder.Environment.IsDevelopment() ? null : "logs/app.log";
    options.HandleExceptions = true;
    options.HandleRejections = true;
});

// Registrar HttpContextAccessor (necesario para contexto)
builder.Services.AddHttpContextAccessor();

// Usar el middleware de seguridad con Winston
app.UseSecurityLogging();
```

### 2. En un Controller

```csharp
public class MiController : ControllerBase
{
    private readonly IWinstonLogger _logger;

    public MiController(IWinstonLogger logger)
    {
        _logger = logger;
    }
}
```

## ?? Uso Básico

### Logs Simples

```csharp
// Logs básicos
_logger.Error("Algo salió mal", exception);
_logger.Warn("Esto es una advertencia");
_logger.Info("Información general");
_logger.Http("Request procesado");
_logger.Debug("Información de debug");
_logger.Silly("Información muy detallada");

// Con metadata
_logger.Info("Usuario logueado", new 
{
    UserId = "123",
    Email = "user@example.com",
    Timestamp = DateTime.UtcNow
});
```

### Logging Contextual

```csharp
// Crear logger con contexto
var contextLogger = _logger
    .WithContext("correlation-id-123", "user-id", "user@email.com")
    .WithHttp("POST", "/api/users", "192.168.1.1", "Mozilla/5.0");

contextLogger.Info("Procesando request contextual");
```

## ?? Extensions Especializadas

### 1. Eventos de Seguridad

```csharp
_logger.LogSecurityEvent("LOGIN_ATTEMPT", "Usuario intenta hacer login", HttpContext, new
{
    IPAddress = "192.168.1.100",
    UserAgent = "Mozilla/5.0...",
    Suspicious = false
});
```

### 2. Acciones de Usuario

```csharp
_logger.LogUserAction("Creó nuevo producto", "user-123", "user@example.com", new
{
    ProductId = "prod-456",
    ProductName = "Widget Premium",
    Price = 29.99
});
```

### 3. Monitoreo de Performance

```csharp
var stopwatch = Stopwatch.StartNew();
// ... operación ...
stopwatch.Stop();

_logger.LogPerformanceIssue("Database Query", stopwatch.ElapsedMilliseconds, 2000);
```

### 4. Eventos de Negocio

```csharp
_logger.LogBusinessEvent("OrderCompleted", new
{
    OrderId = "order-789",
    Amount = 150.75,
    CustomerId = "customer-456"
}, "user-123");
```

### 5. Llamadas a APIs Externas

```csharp
_logger.LogApiCall("PaymentService", "/api/payments", 1250, true, 
    requestData: new { Amount = 100, Currency = "USD" },
    responseData: new { TransactionId = "tx-123", Status = "Success" }
);
```

### 6. Consultas de Base de Datos

```csharp
_logger.LogDatabaseQuery("SELECT * FROM Users WHERE Email = @email", 450, new
{
    Email = "user@example.com"
});
```

### 7. Requests HTTP

```csharp
_logger.LogHttpRequest(HttpContext, responseTime: 250, statusCode: 200);
```

## ?? Configuración Avanzada

### Opciones Completas

```csharp
builder.Services.AddWinstonLogger(options =>
{
    // Nivel de log mínimo
    options.LogLevel = WinstonLogLevel.Info;
    
    // Configuración visual
    options.UseConsoleColors = true;        // Colores en consola
    options.UseIcons = true;                // Iconos Unicode
    options.UseJsonFormat = false;          // Formato JSON vs legible
    
    // Identificación
    options.ServiceName = "MDCRM-Backend";  // Nombre del servicio
    options.DefaultLabel = "API";           // Etiqueta por defecto
    
    // Archivo de log
    options.LogFilePath = "logs/app.log";   // Ruta del archivo (null = no archivo)
    
    // Manejo de errores
    options.HandleExceptions = true;        // Capturar excepciones no manejadas
    options.HandleRejections = true;        // Capturar promises rechazadas
    options.ExitOnError = false;           // No salir en error
});
```

### Configuración por Ambiente

```csharp
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddWinstonLogger(options =>
    {
        options.LogLevel = WinstonLogLevel.Debug;
        options.UseConsoleColors = true;
        options.UseIcons = true;
        options.UseJsonFormat = false; // Formato legible para desarrollo
        options.LogFilePath = null;    // No archivo en desarrollo
    });
}
else
{
    builder.Services.AddWinstonLogger(options =>
    {
        options.LogLevel = WinstonLogLevel.Info;
        options.UseConsoleColors = false; // Sin colores en producción
        options.UseIcons = false;
        options.UseJsonFormat = true;     // JSON para sistemas de logging
        options.LogFilePath = "logs/production.log";
    });
}
```

## ?? Middleware de Seguridad

El middleware integrado proporciona logging automático de:

- ?? **HTTP Requests/Responses** con timing
- ?? **Eventos de seguridad** (intentos de login, accesos no autorizados)
- ?? **Detección de ataques** de fuerza bruta y DDoS
- ??? **Bloqueo automático** de IPs maliciosas
- ??? **Patrones sospechosos** (path traversal, SQL injection)
- ?? **Monitoreo de performance** automático

### Estadísticas de Seguridad

```csharp
// Obtener estadísticas actuales
var stats = SecurityLoggingMiddleware.GetSecurityStats();

// Limpiar datos antiguos manualmente
SecurityLoggingMiddleware.CleanupOldData();
```

## ?? Ejemplos de Output

### Formato de Desarrollo (Coloreado)

```
2025-12-11 17:33:41.529 ?? [INFO] (MDCRM-Backend) [a1b2c3d4...] Aplicación iniciada
2025-12-11 17:34:15.123 ?? [HTTP] Request: GET /api/users
2025-12-11 17:34:15.145 ? [INFO] Response: GET /api/users 200 (22ms)
2025-12-11 17:34:20.001 ?? [WARN] ? Performance Issue: Database query took 3500ms
2025-12-11 17:34:25.555 ?? [WARN] Security Event: LOGIN_ATTEMPT - Usuario intenta hacer login
2025-12-11 17:34:30.999 ? [ERROR] ?? BRUTE FORCE: IP 192.168.1.100 blocked after 5 attempts
```

### Formato JSON (Producción)

```json
{
  "timestamp": "2025-12-11T17:33:41.529Z",
  "level": "info",
  "message": "?? Aplicación iniciada",
  "service": "MDCRM-Backend",
  "correlationId": "a1b2c3d4-e5f6-7890-abcd-ef1234567890",
  "userId": "user-123",
  "userEmail": "user@example.com",
  "ipAddress": "192.168.1.1",
  "method": "GET",
  "path": "/api/users",
  "statusCode": 200,
  "responseTime": 22
}
```

## ?? Controlador de Demo

Para probar todas las funcionalidades, usa el controlador incluido:

```
GET /api/LogDemo/test-logs          - Probar todos los niveles
POST /api/LogDemo/simulate-error    - Simular un error
GET /api/LogDemo/performance-test   - Test de performance
GET /api/LogDemo/security-demo      - Demo de seguridad
GET /api/LogDemo/silly-example      - Ejemplo de todos los niveles
```

## ?? Integración con Microsoft Logging

El sistema funciona **en conjunto** con el logging nativo de ASP.NET Core:

- **Winston Logger**: Para logs de aplicación con formato avanzado
- **Microsoft Logger**: Para logs internos del framework
- **Ambos sistemas coexisten** sin conflictos

## ?? Mejores Prácticas

1. **Usa niveles apropiados**:
   - `Error` solo para errores críticos
   - `Warn` para situaciones que requieren atención
   - `Info` para eventos importantes del negocio
   - `Debug` para información de desarrollo

2. **Incluye contexto relevante**:
   ```csharp
   _logger.WithContext(correlationId, userId, userEmail)
           .Info("Procesando orden", new { OrderId = "123" });
   ```

3. **Usa extensions específicas**:
   ```csharp
   // Mejor que un log genérico
   _logger.LogSecurityEvent("UNAUTHORIZED_ACCESS", "...", context);
   ```

4. **Configura según el ambiente**:
   - Desarrollo: Colores, iconos, nivel Debug
   - Producción: JSON, sin colores, nivel Info

## ?? Conclusión

Este sistema Winston Logger proporciona una experiencia de logging rica y visual similar a Winston de Node.js, manteniendo la compatibilidad total con el ecosistema .NET y añadiendo funcionalidades específicas para aplicaciones web empresariales.

¡Disfruta de tus logs coloridos y organizados! ???