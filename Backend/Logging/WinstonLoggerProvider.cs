using Backend.Logging;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

namespace Backend.Logging
{
    public class WinstonLoggerProvider : ILoggerProvider
    {
        private readonly WinstonLoggerOptions _options;
        private readonly IServiceProvider _serviceProvider;
        private readonly ConcurrentDictionary<string, WinstonMicrosoftLogger> _loggers = new();

        public WinstonLoggerProvider(WinstonLoggerOptions options, IServiceProvider serviceProvider)
        {
            _options = options;
            _serviceProvider = serviceProvider;
        }

        public ILogger CreateLogger(string categoryName)
        {
            return _loggers.GetOrAdd(categoryName, name =>
            {
                var httpContextAccessor = _serviceProvider.GetService<IHttpContextAccessor>();
                var winstonLogger = new WinstonLogger(_options, httpContextAccessor);
                return new WinstonMicrosoftLogger(name, winstonLogger, _options);
            });
        }

        public void Dispose()
        {
            _loggers.Clear();
        }
    }

    public class WinstonMicrosoftLogger : ILogger
    {
        private readonly string _categoryName;
        private readonly WinstonLogger _winstonLogger;
        private readonly WinstonLoggerOptions _options;

        public WinstonMicrosoftLogger(string categoryName, WinstonLogger winstonLogger, WinstonLoggerOptions options)
        {
            _categoryName = categoryName;
            _winstonLogger = winstonLogger;
            _options = options;
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            // Solo procesar logs de nuestra aplicación, no del framework
            if (ShouldSuppress(_categoryName))
                return false;

            return ConvertToWinstonLevel(logLevel) <= _options.LogLevel;
        }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
                return;

            var message = formatter(state, exception);
            var winstonLevel = ConvertToWinstonLevel(logLevel);

            // Agregar información del CategoryName si no es de nuestra aplicación
            var enrichedMessage = _categoryName.StartsWith("Backend.") 
                ? message 
                : $"[{GetSimpleCategoryName(_categoryName)}] {message}";

            _winstonLogger.Log(winstonLevel, enrichedMessage, exception);
        }

        private bool ShouldSuppress(string categoryName)
        {
            // Suprimir logs del framework de Microsoft para evitar ruido
            var suppressedCategories = new[]
            {
                "Microsoft.AspNetCore.Hosting.Diagnostics",
                "Microsoft.AspNetCore.Routing.EndpointMiddleware",
                "Microsoft.AspNetCore.StaticFiles.StaticFileMiddleware",
                "Microsoft.EntityFrameworkCore.Database.Command",
                "Microsoft.EntityFrameworkCore.Infrastructure",
                "Microsoft.EntityFrameworkCore.Migrations",
                "Microsoft.Extensions.Hosting.Internal.Host",
                "System.Net.Http.HttpClient"
            };

            return suppressedCategories.Any(category => categoryName.StartsWith(category));
        }

        private string GetSimpleCategoryName(string fullCategoryName)
        {
            if (fullCategoryName.StartsWith("Microsoft.AspNetCore."))
                return "ASP.NET";
            if (fullCategoryName.StartsWith("Microsoft.EntityFrameworkCore."))
                return "EF Core";
            if (fullCategoryName.StartsWith("Microsoft.Extensions."))
                return "Extensions";
            if (fullCategoryName.StartsWith("Microsoft."))
                return "Microsoft";

            var parts = fullCategoryName.Split('.');
            return parts.Length > 2 ? $"{parts[0]}.{parts[1]}" : fullCategoryName;
        }

        private WinstonLogLevel ConvertToWinstonLevel(LogLevel logLevel)
        {
            return logLevel switch
            {
                LogLevel.Critical => WinstonLogLevel.Error,
                LogLevel.Error => WinstonLogLevel.Error,
                LogLevel.Warning => WinstonLogLevel.Warn,
                LogLevel.Information => WinstonLogLevel.Info,
                LogLevel.Debug => WinstonLogLevel.Debug,
                LogLevel.Trace => WinstonLogLevel.Silly,
                _ => WinstonLogLevel.Info
            };
        }
    }
}