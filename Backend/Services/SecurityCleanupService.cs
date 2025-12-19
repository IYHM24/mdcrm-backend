using Backend.Middlewares;

namespace Backend.Services
{
    public class SecurityCleanupService : BackgroundService
    {
        private readonly ILogger<SecurityCleanupService> _logger;
        private readonly TimeSpan _cleanupInterval = TimeSpan.FromMinutes(10); // Limpiar cada 10 minutos

        public SecurityCleanupService(ILogger<SecurityCleanupService> logger)
        {
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    _logger.LogInformation("Running security data cleanup...");
                    
                    // Limpiar datos antiguos del middleware de seguridad
                    SecurityLoggingMiddleware.CleanupOldData();
                    
                    _logger.LogInformation("Security data cleanup completed successfully");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error during security data cleanup");
                }

                // Esperar hasta la próxima limpieza
                await Task.Delay(_cleanupInterval, stoppingToken);
            }
        }
    }
}