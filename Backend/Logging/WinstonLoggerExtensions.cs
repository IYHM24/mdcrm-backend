using Backend.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Backend.Logging
{
    public static class WinstonLoggerExtensions
    {
        public static IServiceCollection AddWinstonLogger(this IServiceCollection services, Action<WinstonLoggerOptions>? configure = null)
        {
            var options = new WinstonLoggerOptions();
            configure?.Invoke(options);

            services.AddSingleton(options);
            services.AddSingleton<WinstonLoggerFactory>();
            
            // Registrar como singleton para evitar problemas con middleware
            services.AddSingleton<IWinstonLogger>(provider =>
            {
                var factory = provider.GetRequiredService<WinstonLoggerFactory>();
                return factory.CreateLogger();
            });

            return services;
        }

        public static IServiceCollection AddWinstonLogger(this IServiceCollection services, WinstonLoggerOptions options)
        {
            services.AddSingleton(options);
            services.AddSingleton<WinstonLoggerFactory>();
            
            services.AddSingleton<IWinstonLogger>(provider =>
            {
                var factory = provider.GetRequiredService<WinstonLoggerFactory>();
                return factory.CreateLogger();
            });

            return services;
        }

        // Nueva extensión para integrar con Microsoft Logging
        public static ILoggingBuilder AddWinston(this ILoggingBuilder builder, IServiceProvider serviceProvider)
        {
            var options = serviceProvider.GetRequiredService<WinstonLoggerOptions>();
            
            // Solo agregar el provider si no estamos suprimiendo los logs de Microsoft
            if (!options.SuppressMicrosoftLogs)
            {
                builder.AddProvider(new WinstonLoggerProvider(options, serviceProvider));
            }

            return builder;
        }

        // Extension methods para logging rápido
        public static void LogHttpRequest(this IWinstonLogger logger, HttpContext context, long? responseTime = null, int? statusCode = null)
        {
            var method = context.Request.Method;
            var path = context.Request.Path.Value ?? "";
            var ip = GetClientIP(context);
            var userAgent = context.Request.Headers["User-Agent"].FirstOrDefault();

            var contextLogger = logger.WithHttp(method, path, ip, userAgent);

            var message = statusCode.HasValue 
                ? $"{method} {path} - {statusCode}"
                : $"{method} {path}";

            var meta = new Dictionary<string, object>
            {
                ["method"] = method,
                ["path"] = path,
                ["ipAddress"] = ip ?? "",
                ["userAgent"] = userAgent ?? ""
            };

            if (responseTime.HasValue)
                meta["responseTime"] = responseTime.Value;

            if (statusCode.HasValue)
                meta["statusCode"] = statusCode.Value;

            contextLogger.Http(message, meta);
        }

        public static void LogSecurityEvent(this IWinstonLogger logger, string eventType, string description, HttpContext? context = null, object? additionalData = null)
        {
            var meta = new Dictionary<string, object>
            {
                ["eventType"] = eventType,
                ["description"] = description
            };

            if (context != null)
            {
                meta["ipAddress"] = GetClientIP(context)!;
                meta["userAgent"] = context.Request.Headers["User-Agent"].FirstOrDefault() ?? "";
                meta["path"] = context.Request.Path.Value ?? "";
                meta["method"] = context.Request.Method;
                
                // Agregar información de contexto de ASP.NET Core
                meta["requestId"] = context.TraceIdentifier;
                meta["connectionId"] = context.Connection.Id ?? "unknown";
                
                var traceId = System.Diagnostics.Activity.Current?.TraceId.ToString();
                if (!string.IsNullOrEmpty(traceId))
                    meta["traceId"] = traceId;
                
                var spanId = System.Diagnostics.Activity.Current?.SpanId.ToString();
                if (!string.IsNullOrEmpty(spanId))
                    meta["spanId"] = spanId;
            }

            if (additionalData != null)
            {
                meta["additionalData"] = additionalData;
            }

            var message = $"?? Security Event: {eventType} - {description}";
            logger.Warn(message, meta);
        }

        public static void LogPerformanceIssue(this IWinstonLogger logger, string operation, long durationMs, int? threshold = null, object? meta = null)
        {
            threshold ??= 5000; // 5 segundos por defecto

            if (durationMs > threshold)
            {
                var metaDict = new Dictionary<string, object>
                {
                    ["operation"] = operation,
                    ["durationMs"] = durationMs,
                    ["threshold"] = threshold.Value,
                    ["severity"] = durationMs > threshold * 2 ? "critical" : "warning"
                };

                if (meta != null)
                {
                    metaDict["details"] = meta;
                }

                var message = $"? Performance Issue: {operation} took {durationMs}ms (threshold: {threshold}ms)";
                logger.Warn(message, metaDict);
            }
        }

        public static void LogDatabaseQuery(this IWinstonLogger logger, string query, long durationMs, object? parameters = null)
        {
            var meta = new Dictionary<string, object>
            {
                ["query"] = query,
                ["durationMs"] = durationMs
            };

            if (parameters != null)
            {
                meta["parameters"] = parameters;
            }

            // Log con diferentes niveles basado en la duración
            if (durationMs > 5000) // > 5 segundos
            {
                logger.Warn($"?? Slow Database Query ({durationMs}ms): {query}", meta);
            }
            else if (durationMs > 1000) // > 1 segundo
            {
                logger.Info($"?? Database Query ({durationMs}ms): {query}", meta);
            }
            else
            {
                logger.Debug($"?? Database Query ({durationMs}ms): {query}", meta);
            }
        }

        public static void LogUserAction(this IWinstonLogger logger, string action, string? userId = null, string? userEmail = null, object? details = null)
        {
            var meta = new Dictionary<string, object>
            {
                ["action"] = action
            };

            if (!string.IsNullOrEmpty(userId))
                meta["userId"] = userId;

            if (!string.IsNullOrEmpty(userEmail))
                meta["userEmail"] = userEmail;

            if (details != null)
                meta["details"] = details;

            var message = $"?? User Action: {action}";
            if (!string.IsNullOrEmpty(userEmail))
                message += $" by {userEmail}";
            else if (!string.IsNullOrEmpty(userId))
                message += $" by user {userId}";

            logger.Info(message, meta);
        }

        public static void LogBusinessEvent(this IWinstonLogger logger, string eventName, object? data = null, string? userId = null)
        {
            var meta = new Dictionary<string, object>
            {
                ["eventName"] = eventName,
                ["eventType"] = "business"
            };

            if (!string.IsNullOrEmpty(userId))
                meta["userId"] = userId;

            if (data != null)
                meta["data"] = data;

            var message = $"?? Business Event: {eventName}";
            logger.Info(message, meta);
        }

        public static void LogApiCall(this IWinstonLogger logger, string serviceName, string endpoint, long durationMs, bool success, object? requestData = null, object? responseData = null)
        {
            var meta = new Dictionary<string, object>
            {
                ["serviceName"] = serviceName,
                ["endpoint"] = endpoint,
                ["durationMs"] = durationMs,
                ["success"] = success
            };

            if (requestData != null)
                meta["requestData"] = requestData;

            if (responseData != null)
                meta["responseData"] = responseData;

            var icon = success ? "?" : "?";
            var status = success ? "Success" : "Failed";
            var message = $"{icon} External API Call: {serviceName} {endpoint} - {status} ({durationMs}ms)";

            if (success)
            {
                logger.Info(message, meta);
            }
            else
            {
                logger.Error(message, meta: meta);
            }
        }

        private static string? GetClientIP(HttpContext context)
        {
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
    }
}