using Backend.Logging;
using Microsoft.Extensions.Logging;
using System.Security.Claims;
using System.Text.Json;

namespace Backend.Logging
{
    public class WinstonLogger : IWinstonLogger
    {
        private readonly WinstonLoggerOptions _options;
        private readonly IHttpContextAccessor? _httpContextAccessor;
        
        private string? _correlationId;
        private string? _userId;
        private string? _userEmail;
        private string? _httpMethod;
        private string? _requestPath;
        private string? _ipAddress;
        private string? _userAgent;

        public WinstonLogger(WinstonLoggerOptions options, IHttpContextAccessor? httpContextAccessor = null)
        {
            _options = options;
            _httpContextAccessor = httpContextAccessor;
        }

        public void Error(string message, Exception? exception = null, object? meta = null)
            => Log(WinstonLogLevel.Error, message, exception, meta);

        public void Warn(string message, object? meta = null)
            => Log(WinstonLogLevel.Warn, message, null, meta);

        public void Info(string message, object? meta = null)
            => Log(WinstonLogLevel.Info, message, null, meta);

        public void Http(string message, object? meta = null)
            => Log(WinstonLogLevel.Http, message, null, meta);

        public void Verbose(string message, object? meta = null)
            => Log(WinstonLogLevel.Verbose, message, null, meta);

        public void Debug(string message, object? meta = null)
            => Log(WinstonLogLevel.Debug, message, null, meta);

        public void Silly(string message, object? meta = null)
            => Log(WinstonLogLevel.Silly, message, null, meta);

        public void Log(WinstonLogLevel level, string message, Exception? exception = null, object? meta = null)
        {
            if (!ShouldLog(level))
                return;

            var entry = CreateLogEntry(level, message, exception, meta);

            // Solo mostrar en consola con formato Winston si está habilitado
            if (_options.UseConsoleColors && !Console.IsOutputRedirected)
            {
                var coloredMessage = WinstonColorFormatter.FormatConsole(entry, true, _options.UseIcons);
                Console.WriteLine(coloredMessage);
            }
            else if (!_options.UseConsoleColors)
            {
                // Si no se usan colores, mostrar formato simple en consola
                var plainMessage = WinstonColorFormatter.FormatConsole(entry, false, _options.UseIcons);
                Console.WriteLine(plainMessage);
            }

            // Write to file if configured (evitar envío a Microsoft Logger para evitar duplicación)
            if (!string.IsNullOrEmpty(_options.LogFilePath))
            {
                WriteToFile(entry);
            }
        }

        public IWinstonLogger WithContext(string correlationId, string? userId = null, string? userEmail = null)
        {
            var clone = Clone();
            clone._correlationId = correlationId;
            clone._userId = userId;
            clone._userEmail = userEmail;
            return clone;
        }

        public IWinstonLogger WithHttp(string method, string path, string? ipAddress = null, string? userAgent = null)
        {
            var clone = Clone();
            clone._httpMethod = method;
            clone._requestPath = path;
            clone._ipAddress = ipAddress;
            clone._userAgent = userAgent;
            return clone;
        }

        private WinstonLogger Clone()
        {
            return new WinstonLogger(_options, _httpContextAccessor)
            {
                _correlationId = _correlationId,
                _userId = _userId,
                _userEmail = _userEmail,
                _httpMethod = _httpMethod,
                _requestPath = _requestPath,
                _ipAddress = _ipAddress,
                _userAgent = _userAgent
            };
        }

        private WinstonLogEntry CreateLogEntry(WinstonLogLevel level, string message, Exception? exception, object? meta)
        {
            // Obtener información del contexto HTTP actual
            var context = _httpContextAccessor?.HttpContext;
            var currentTraceId = System.Diagnostics.Activity.Current?.TraceId.ToString();
            var currentSpanId = System.Diagnostics.Activity.Current?.SpanId.ToString();

            var entry = new WinstonLogEntry
            {
                Level = level,
                Message = message,
                Exception = exception,
                Service = _options.ServiceName,
                Label = _options.DefaultLabel,
                CorrelationId = _correlationId ?? GetCorrelationIdFromContext() ?? currentTraceId,
                UserId = _userId ?? GetUserIdFromContext(),
                UserEmail = _userEmail ?? GetUserEmailFromContext(),
                HttpMethod = _httpMethod ?? GetHttpMethodFromContext(),
                RequestPath = _requestPath ?? GetRequestPathFromContext(),
                IPAddress = _ipAddress ?? GetIPAddressFromContext(),
                UserAgent = _userAgent ?? GetUserAgentFromContext()
            };

            // Agregar información de tracing si está disponible
            if (meta != null)
            {
                var metaDict = ConvertMetaToDict(meta);
                
                // Agregar información de contexto ASP.NET Core
                if (context != null)
                {
                    metaDict["connectionId"] = context.Connection.Id ?? "unknown";
                    metaDict["requestId"] = context.TraceIdentifier;
                    
                    if (!string.IsNullOrEmpty(currentTraceId))
                        metaDict["traceId"] = currentTraceId;
                    if (!string.IsNullOrEmpty(currentSpanId))
                        metaDict["spanId"] = currentSpanId;
                }
                
                entry.Meta = metaDict;
            }
            else if (context != null)
            {
                entry.Meta = new Dictionary<string, object>
                {
                    ["connectionId"] = context.Connection.Id ?? "unknown",
                    ["requestId"] = context.TraceIdentifier
                };
                
                if (!string.IsNullOrEmpty(currentTraceId))
                    entry.Meta["traceId"] = currentTraceId;
                if (!string.IsNullOrEmpty(currentSpanId))
                    entry.Meta["spanId"] = currentSpanId;
            }

            return entry;
        }

        private Dictionary<string, object> ConvertMetaToDict(object meta)
        {
            if (meta is Dictionary<string, object> dict)
                return dict;

            try
            {
                var json = JsonSerializer.Serialize(meta);
                var result = JsonSerializer.Deserialize<Dictionary<string, object>>(json);
                return result ?? new Dictionary<string, object>();
            }
            catch
            {
                return new Dictionary<string, object> { ["data"] = meta.ToString() ?? "" };
            }
        }

        private string? GetCorrelationIdFromContext()
        {
            var context = _httpContextAccessor?.HttpContext;
            if (context?.Items.TryGetValue("CorrelationId", out var correlationId) == true)
            {
                return correlationId?.ToString();
            }
            return null;
        }

        private string? GetUserIdFromContext()
        {
            var user = _httpContextAccessor?.HttpContext?.User;
            return user?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        }

        private string? GetUserEmailFromContext()
        {
            var user = _httpContextAccessor?.HttpContext?.User;
            return user?.FindFirst(ClaimTypes.Email)?.Value;
        }

        private string? GetHttpMethodFromContext()
        {
            return _httpContextAccessor?.HttpContext?.Request?.Method;
        }

        private string? GetRequestPathFromContext()
        {
            return _httpContextAccessor?.HttpContext?.Request?.Path.Value;
        }

        private string? GetIPAddressFromContext()
        {
            var context = _httpContextAccessor?.HttpContext;
            if (context == null) return null;

            var forwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
            if (!string.IsNullOrEmpty(forwardedFor))
            {
                return forwardedFor.Split(',')[0].Trim();
            }

            var realIP = context.Request.Headers["X-Real-IP"].FirstOrDefault();
            if (!string.IsNullOrEmpty(realIP))
            {
                return realIP;
            }

            return context.Connection.RemoteIpAddress?.ToString();
        }

        private string? GetUserAgentFromContext()
        {
            return _httpContextAccessor?.HttpContext?.Request?.Headers["User-Agent"].FirstOrDefault();
        }

        private bool ShouldLog(WinstonLogLevel level)
        {
            return (int)level <= (int)_options.LogLevel;
        }

        private void WriteToFile(WinstonLogEntry entry)
        {
            try
            {
                var logLine = _options.UseJsonFormat 
                    ? WinstonColorFormatter.FormatJson(entry)
                    : WinstonColorFormatter.FormatConsole(entry, false, false);

                var directory = Path.GetDirectoryName(_options.LogFilePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.AppendAllTextAsync(_options.LogFilePath!, logLine + Environment.NewLine);
            }
            catch (Exception ex)
            {
                // Usar Console.WriteLine para evitar recursión infinita
                Console.WriteLine($"? Failed to write to log file: {_options.LogFilePath} - {ex.Message}");
            }
        }
    }

    public class WinstonLoggerOptions
    {
        public WinstonLogLevel LogLevel { get; set; } = WinstonLogLevel.Info;
        public bool UseConsoleColors { get; set; } = true;
        public bool UseIcons { get; set; } = true;
        public bool UseJsonFormat { get; set; } = false;
        public string? ServiceName { get; set; }
        public string? DefaultLabel { get; set; }
        public string? LogFilePath { get; set; }
        public bool HandleExceptions { get; set; } = true;
        public bool HandleRejections { get; set; } = true;
        public bool ExitOnError { get; set; } = false;
        public bool SuppressMicrosoftLogs { get; set; } = true; // Nueva opción para evitar duplicación
    }

    // Factory para crear instancias configuradas
    public class WinstonLoggerFactory
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly WinstonLoggerOptions _options;

        public WinstonLoggerFactory(IServiceProvider serviceProvider, WinstonLoggerOptions options)
        {
            _serviceProvider = serviceProvider;
            _options = options;
        }

        public IWinstonLogger CreateLogger()
        {
            var httpContextAccessor = _serviceProvider.GetService<IHttpContextAccessor>();
            return new WinstonLogger(_options, httpContextAccessor);
        }

        public IWinstonLogger CreateLogger(string label)
        {
            var httpContextAccessor = _serviceProvider.GetService<IHttpContextAccessor>();
            var options = new WinstonLoggerOptions
            {
                LogLevel = _options.LogLevel,
                UseConsoleColors = _options.UseConsoleColors,
                UseIcons = _options.UseIcons,
                UseJsonFormat = _options.UseJsonFormat,
                ServiceName = _options.ServiceName,
                DefaultLabel = label,
                LogFilePath = _options.LogFilePath,
                HandleExceptions = _options.HandleExceptions,
                HandleRejections = _options.HandleRejections,
                ExitOnError = _options.ExitOnError,
                SuppressMicrosoftLogs = _options.SuppressMicrosoftLogs
            };
            return new WinstonLogger(options, httpContextAccessor);
        }
    }
}