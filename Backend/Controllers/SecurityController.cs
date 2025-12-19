using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Backend.Middlewares;

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")] // Solo administradores pueden ver estadísticas de seguridad
    public class SecurityController : ControllerBase
    {
        private readonly ILogger<SecurityController> _logger;

        public SecurityController(ILogger<SecurityController> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Obtiene estadísticas de seguridad en tiempo real
        /// </summary>
        [HttpGet("stats")]
        public IActionResult GetSecurityStats()
        {
            try
            {
                var stats = SecurityLoggingMiddleware.GetSecurityStats();
                return Ok(new
                {
                    timestamp = DateTime.UtcNow,
                    statistics = stats,
                    message = "Security statistics retrieved successfully"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving security statistics");
                return StatusCode(500, new { message = "Error retrieving security statistics" });
            }
        }

        /// <summary>
        /// Fuerza la limpieza de datos antiguos de seguridad
        /// </summary>
        [HttpPost("cleanup")]
        public IActionResult ForceCleanup()
        {
            try
            {
                SecurityLoggingMiddleware.CleanupOldData();
                _logger.LogInformation("Manual security data cleanup executed by admin user {UserId}", 
                    User.FindFirst("sub")?.Value ?? "Unknown");
                
                return Ok(new { message = "Security data cleanup executed successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during manual security cleanup");
                return StatusCode(500, new { message = "Error during security cleanup" });
            }
        }

        /// <summary>
        /// Obtiene alertas de seguridad recientes (este endpoint requeriría una implementación de almacenamiento)
        /// </summary>
        [HttpGet("alerts")]
        public IActionResult GetSecurityAlerts([FromQuery] int? hours = 24)
        {
            // TODO: Implementar almacenamiento de alertas en base de datos
            // Por ahora retornamos un placeholder
            
            return Ok(new
            {
                timestamp = DateTime.UtcNow,
                period_hours = hours,
                alerts = new[]
                {
                    new
                    {
                        timestamp = DateTime.UtcNow.AddHours(-2),
                        type = "Brute Force",
                        severity = "High",
                        ip = "192.168.1.100",
                        details = "IP blocked after 5 failed login attempts"
                    }
                },
                message = "Security alerts retrieved successfully (placeholder implementation)"
            });
        }

        /// <summary>
        /// Endpoint para desbloquear una IP manualmente (emergencia)
        /// </summary>
        [HttpPost("unblock-ip")]
        public IActionResult UnblockIP([FromBody] UnblockIPRequest request)
        {
            try
            {
                // TODO: Implementar desbloqueo manual de IPs
                // Esto requeriría extender el SecurityLoggingMiddleware para permitir desbloqueos manuales
                
                _logger.LogWarning("Manual IP unblock requested by admin {UserId} for IP {IP}", 
                    User.FindFirst("sub")?.Value ?? "Unknown", request.IPAddress);

                return Ok(new { message = $"IP {request.IPAddress} unblock requested (not implemented yet)" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during manual IP unblock for {IP}", request.IPAddress);
                return StatusCode(500, new { message = "Error during IP unblock" });
            }
        }
    }

    public class UnblockIPRequest
    {
        public string IPAddress { get; set; } = string.Empty;
        public string? Reason { get; set; }
    }
}