using Microsoft.AspNetCore.Mvc;
using Backend.Logging;
using Microsoft.AspNetCore.Authorization;

namespace Backend.Controllers
{
    /// <summary>
    /// Controlador de demostración del sistema Winston Logger
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class LogDemoController : ControllerBase
    {
        private readonly IWinstonLogger _logger;

        public LogDemoController(IWinstonLogger logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Demuestra todos los niveles de logging de Winston
        /// </summary>
        /// <returns>Resultado de la prueba de logging</returns>
        /// <response code="200">Prueba de logging completada exitosamente</response>
        [HttpGet("test-logs")]
        public IActionResult TestLogs()
        {
            // Ejemplos de diferentes tipos de logs
            _logger.Info("?? Testing Winston logger functionality");

            _logger.Debug("?? Debug message - detailed information for developers");
            
            _logger.Verbose("?? Verbose message - even more detailed information");
            
            _logger.Http("?? HTTP message - web request information");
            
            _logger.Warn("?? Warning message - something might be wrong", new
            {
                Component = "LogDemo",
                Recommendation = "Check this issue"
            });

            // Ejemplo de log de performance
            _logger.LogPerformanceIssue("Test Operation", 2500, 2000, new
            {
                Operation = "Database query",
                Complexity = "High"
            });

            // Ejemplo de log de acción de usuario
            _logger.LogUserAction("Viewed log demo", "12345", "user@example.com", new
            {
                IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                UserAgent = HttpContext.Request.Headers["User-Agent"].FirstOrDefault()
            });

            // Ejemplo de log de evento de negocio
            _logger.LogBusinessEvent("LogDemoAccessed", new
            {
                Timestamp = DateTime.UtcNow,
                Source = "API"
            });

            return Ok(new
            {
                Message = "Log test completed successfully! Check your console and logs.",
                Timestamp = DateTime.UtcNow,
                LogLevels = new[] { "Error", "Warn", "Info", "Http", "Verbose", "Debug", "Silly" },
                Features = new[]
                {
                    "Colored console output",
                    "JSON formatting option", 
                    "Context-aware logging",
                    "Performance monitoring",
                    "Security event logging",
                    "File output support"
                },
                CorrelationId = HttpContext.Items["CorrelationId"]?.ToString()
            });
        }

        /// <summary>
        /// Simula un error para demostrar el logging de excepciones
        /// </summary>
        /// <returns>Error simulado con logging completo</returns>
        /// <response code="400">Error simulado para demostración</response>
        [HttpPost("simulate-error")]
        public IActionResult SimulateError()
        {
            try
            {
                // Simular un error
                throw new InvalidOperationException("This is a simulated error for logging demonstration");
            }
            catch (Exception ex)
            {
                _logger.Error("?? Simulated error occurred", ex, new
                {
                    Controller = nameof(LogDemoController),
                    Action = nameof(SimulateError),
                    Timestamp = DateTime.UtcNow,
                    UserAgent = HttpContext.Request.Headers["User-Agent"].FirstOrDefault()
                });

                return BadRequest(new
                {
                    Error = "Simulated error for demo purposes",
                    Message = "Check the logs to see error formatting with Winston logger",
                    CorrelationId = HttpContext.Items["CorrelationId"]?.ToString()
                });
            }
        }

        /// <summary>
        /// Ejecuta prueba de performance con monitoreo automático
        /// </summary>
        /// <returns>Resultados de la prueba de performance</returns>
        /// <response code="200">Prueba de performance completada</response>
        [HttpGet("performance-test")]
        public async Task<IActionResult> PerformanceTest()
        {
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            
            _logger.Info("????? Starting performance test...");

            // Simular operación lenta
            await Task.Delay(1500);
            
            stopwatch.Stop();

            // Log automático de performance
            _logger.LogPerformanceIssue("Performance Test Operation", stopwatch.ElapsedMilliseconds, 1000);

            // Log de llamada a API externa simulada
            _logger.LogApiCall("External Service", "/api/data", 750, true, 
                new { Query = "test" }, 
                new { Count = 100, Success = true });

            return Ok(new
            {
                Message = "Performance test completed",
                ElapsedMs = stopwatch.ElapsedMilliseconds,
                Note = "Check logs for performance monitoring examples",
                CorrelationId = HttpContext.Items["CorrelationId"]?.ToString()
            });
        }

        /// <summary>
        /// Demuestra logging de eventos de seguridad
        /// </summary>
        /// <returns>Resultado de la demostración de seguridad</returns>
        /// <response code="200">Demo de seguridad completada</response>
        [HttpGet("security-demo")]
        public IActionResult SecurityDemo()
        {
            // Ejemplos de logs de seguridad
            _logger.LogSecurityEvent("DEMO_EVENT", "Security logging demonstration", HttpContext, new
            {
                DemoType = "Security",
                SafeOperation = true
            });

            var clientIP = HttpContext.Connection.RemoteIpAddress?.ToString();
            
            _logger.Info($"?? Security demo accessed from IP: {clientIP}");

            return Ok(new
            {
                Message = "Security demo completed",
                Note = "Check logs for security event examples",
                ClientIP = clientIP,
                CorrelationId = HttpContext.Items["CorrelationId"]?.ToString()
            });
        }

        /// <summary>
        /// Demuestra todos los niveles de logging con ejemplos detallados
        /// </summary>
        /// <returns>Explicación de todos los niveles de logging</returns>
        /// <response code="200">Demostración de niveles completada</response>
        [HttpGet("log-levels-demo")]
        public IActionResult LogLevelsDemo()
        {
            _logger.Silly("?? Silly level - Lowest priority, used for very detailed debugging", new
            {
                Fun = true,
                Importance = "Very Low",
                Purpose = "Development debugging only"
            });

            _logger.Debug("?? Debug level - Detailed debugging information for developers", new
            {
                Component = "LogDemo",
                Method = "LogLevelsDemo",
                Timestamp = DateTime.UtcNow
            });

            _logger.Verbose("?? Verbose level - Detailed operational information", new
            {
                Operation = "Level demonstration",
                Details = "This provides more context than Info but less than Debug"
            });

            _logger.Http("?? HTTP level - HTTP request/response specific information", new
            {
                RequestMethod = "GET",
                RequestPath = "/api/LogDemo/log-levels-demo",
                StatusCode = 200
            });

            _logger.Info("?? Info level - General application information", new
            {
                Message = "This is the standard level for normal application flow",
                Visibility = "Production logs"
            });

            _logger.Warn("?? Warn level - Warning conditions that need attention", new
            {
                Issue = "This indicates something that might become a problem",
                Action = "Should be monitored and potentially addressed"
            });

            return Ok(new
            {
                Message = "All log levels demonstrated",
                Note = "Log levels shown from lowest (silly) to highest (error)",
                LogLevels = new[]
                {
                    new { Level = "Silly", Priority = 6, Description = "Very detailed debugging", Icon = "??" },
                    new { Level = "Debug", Priority = 5, Description = "Debugging information", Icon = "??" },
                    new { Level = "Verbose", Priority = 4, Description = "Detailed operational info", Icon = "??" },
                    new { Level = "Http", Priority = 3, Description = "HTTP request/response info", Icon = "??" },
                    new { Level = "Info", Priority = 2, Description = "General information", Icon = "??" },
                    new { Level = "Warn", Priority = 1, Description = "Warning conditions", Icon = "??" },
                    new { Level = "Error", Priority = 0, Description = "Error conditions", Icon = "?" }
                },
                Hierarchy = "silly < debug < verbose < http < info < warn < error",
                CorrelationId = HttpContext.Items["CorrelationId"]?.ToString()
            });
        }

        /// <summary>
        /// Demuestra logging con contexto de usuario autenticado
        /// </summary>
        /// <returns>Demo de logging con autenticación</returns>
        /// <response code="200">Demo con usuario autenticado</response>
        /// <response code="401">Usuario no autenticado</response>
        [HttpGet("authenticated-logging")]
        [Authorize]
        public IActionResult AuthenticatedLogging()
        {
            var userId = User.FindFirst("sub")?.Value ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var userEmail = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;

            _logger.LogUserAction("Accessed authenticated logging demo", userId, userEmail, new
            {
                Endpoint = "/api/LogDemo/authenticated-logging",
                AuthenticationMethod = "JWT",
                Claims = User.Claims.Select(c => new { c.Type, c.Value }).ToArray()
            });

            _logger.Info("?? Authenticated user accessed logging demo", new
            {
                UserId = userId,
                UserEmail = userEmail,
                IsAuthenticated = User.Identity?.IsAuthenticated,
                Roles = User.Claims.Where(c => c.Type == System.Security.Claims.ClaimTypes.Role).Select(c => c.Value).ToArray()
            });

            return Ok(new
            {
                Message = "Authenticated logging demo completed",
                UserInfo = new
                {
                    UserId = userId,
                    UserEmail = userEmail,
                    IsAuthenticated = User.Identity?.IsAuthenticated,
                    Roles = User.Claims.Where(c => c.Type == System.Security.Claims.ClaimTypes.Role).Select(c => c.Value).ToArray()
                },
                Note = "Check logs to see how user context is automatically captured",
                CorrelationId = HttpContext.Items["CorrelationId"]?.ToString()
            });
        }
    }
}