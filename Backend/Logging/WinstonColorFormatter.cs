using Backend.Logging;
using System.Text;
using System.Text.Json;

namespace Backend.Logging
{
    public class WinstonColorFormatter
    {
        private static readonly Dictionary<WinstonLogLevel, ConsoleColor> LevelColors = new()
        {
            { WinstonLogLevel.Error, ConsoleColor.Red },
            { WinstonLogLevel.Warn, ConsoleColor.Yellow },
            { WinstonLogLevel.Info, ConsoleColor.Green },
            { WinstonLogLevel.Http, ConsoleColor.Magenta },
            { WinstonLogLevel.Verbose, ConsoleColor.Cyan },
            { WinstonLogLevel.Debug, ConsoleColor.Blue },
            { WinstonLogLevel.Silly, ConsoleColor.Gray }
        };

        private static readonly Dictionary<WinstonLogLevel, string> LevelIcons = new()
        {
            { WinstonLogLevel.Error, "?" },
            { WinstonLogLevel.Warn, "??" },
            { WinstonLogLevel.Info, "??" },
            { WinstonLogLevel.Http, "??" },
            { WinstonLogLevel.Verbose, "??" },
            { WinstonLogLevel.Debug, "??" },
            { WinstonLogLevel.Silly, "??" }
        };

        public static string FormatConsole(WinstonLogEntry entry, bool useColors = true, bool useIcons = true)
        {
            var timestamp = entry.Timestamp.ToString("yyyy-MM-dd HH:mm:ss.fff");
            
            if (useColors && Console.IsOutputRedirected == false)
            {
                return FormatWithColors(entry, timestamp, useIcons);
            }
            else
            {
                return FormatPlain(entry, timestamp, useIcons);
            }
        }

        private static string FormatWithColors(WinstonLogEntry entry, string timestamp, bool useIcons)
        {
            var sb = new StringBuilder();

            // Reset color
            sb.Append("\u001b[0m");
            
            // Timestamp in gray
            sb.Append("\u001b[90m");
            sb.Append(timestamp);
            sb.Append("\u001b[0m");
            
            sb.Append(" ");

            // Icon
            if (useIcons && LevelIcons.TryGetValue(entry.Level, out var icon))
            {
                sb.Append(icon);
                sb.Append(" ");
            }

            // Level with color
            var levelColor = GetAnsiColor(LevelColors[entry.Level]);
            sb.Append(levelColor);
            sb.Append($"[{entry.Level.ToString().ToUpper()}]");
            sb.Append("\u001b[0m"); // Reset
            
            // Service/Label
            if (!string.IsNullOrEmpty(entry.Service) || !string.IsNullOrEmpty(entry.Label))
            {
                sb.Append(" ");
                sb.Append("\u001b[96m"); // Cyan
                sb.Append($"({entry.Service ?? entry.Label})");
                sb.Append("\u001b[0m");
            }

            // Trace/Correlation ID
            if (!string.IsNullOrEmpty(entry.CorrelationId))
            {
                sb.Append(" ");
                sb.Append("\u001b[35m"); // Magenta
                var idDisplay = entry.CorrelationId.Length > 8 ? entry.CorrelationId[..8] + "..." : entry.CorrelationId;
                sb.Append($"[{idDisplay}]");
                sb.Append("\u001b[0m");
            }

            sb.Append(" ");
            
            // Message
            sb.Append("\u001b[1m"); // Bold
            sb.Append(entry.Message);
            sb.Append("\u001b[0m");

            // HTTP Info
            if (!string.IsNullOrEmpty(entry.HttpMethod) && !string.IsNullOrEmpty(entry.RequestPath))
            {
                sb.Append(" ");
                sb.Append("\u001b[33m"); // Yellow
                sb.Append($"{entry.HttpMethod} {entry.RequestPath}");
                if (entry.StatusCode.HasValue)
                {
                    var statusColor = GetStatusCodeColor(entry.StatusCode.Value);
                    sb.Append(" ");
                    sb.Append(statusColor);
                    sb.Append(entry.StatusCode.Value);
                    sb.Append("\u001b[0m");
                }
                if (entry.ResponseTime.HasValue)
                {
                    sb.Append(" ");
                    sb.Append("\u001b[90m"); // Gray
                    sb.Append($"({entry.ResponseTime}ms)");
                    sb.Append("\u001b[0m");
                }
            }

            // User info
            if (!string.IsNullOrEmpty(entry.UserId) || !string.IsNullOrEmpty(entry.UserEmail))
            {
                sb.Append(" ");
                sb.Append("\u001b[94m"); // Light blue
                sb.Append($"?? {entry.UserEmail ?? entry.UserId}");
                sb.Append("\u001b[0m");
            }

            // IP Address
            if (!string.IsNullOrEmpty(entry.IPAddress))
            {
                sb.Append(" ");
                sb.Append("\u001b[90m"); // Gray
                sb.Append($"?? {entry.IPAddress}");
                sb.Append("\u001b[0m");
            }

            // Context info (TraceId, SpanId, etc.)
            if (entry.Meta != null && entry.Meta.Any())
            {
                // Mostrar información de contexto relevante en la misma línea
                if (entry.Meta.TryGetValue("requestId", out var requestId))
                {
                    sb.Append(" ");
                    sb.Append("\u001b[90m"); // Gray
                    sb.Append($"?? {requestId}");
                    sb.Append("\u001b[0m");
                }

                if (entry.Meta.TryGetValue("connectionId", out var connectionId))
                {
                    sb.Append(" ");
                    sb.Append("\u001b[90m"); // Gray
                    sb.Append($"?? {connectionId}");
                    sb.Append("\u001b[0m");
                }
            }

            // Exception
            if (entry.Exception != null)
            {
                sb.AppendLine();
                sb.Append("\u001b[91m"); // Light red
                sb.Append($"  ?? Exception: {entry.Exception.GetType().Name}: {entry.Exception.Message}");
                sb.Append("\u001b[0m");
                
                if (!string.IsNullOrEmpty(entry.Exception.StackTrace))
                {
                    sb.AppendLine();
                    sb.Append("\u001b[90m"); // Gray
                    var stackLines = entry.Exception.StackTrace.Split('\n').Take(3); // Primeras 3 líneas
                    foreach (var line in stackLines)
                    {
                        sb.AppendLine($"    {line.Trim()}");
                    }
                    sb.Append("\u001b[0m");
                }
            }

            // Meta data (solo lo relevante que no se mostró arriba)
            if (entry.Meta != null && entry.Meta.Any())
            {
                var relevantMeta = entry.Meta.Where(kvp => 
                    !new[] { "requestId", "connectionId", "traceId", "spanId" }.Contains(kvp.Key))
                    .ToDictionary(kvp => kvp.Key, kvp => kvp.Value);

                if (relevantMeta.Any())
                {
                    sb.AppendLine();
                    sb.Append("\u001b[36m"); // Cyan
                    sb.Append("  ?? ");
                    sb.Append(JsonSerializer.Serialize(relevantMeta, new JsonSerializerOptions { WriteIndented = false }));
                    sb.Append("\u001b[0m");
                }
            }

            return sb.ToString();
        }

        private static string FormatPlain(WinstonLogEntry entry, string timestamp, bool useIcons)
        {
            var sb = new StringBuilder();

            sb.Append(timestamp);
            sb.Append(" ");

            if (useIcons && LevelIcons.TryGetValue(entry.Level, out var icon))
            {
                sb.Append(icon);
                sb.Append(" ");
            }

            sb.Append($"[{entry.Level.ToString().ToUpper()}]");

            if (!string.IsNullOrEmpty(entry.Service) || !string.IsNullOrEmpty(entry.Label))
            {
                sb.Append($" ({entry.Service ?? entry.Label})");
            }

            if (!string.IsNullOrEmpty(entry.CorrelationId))
            {
                var idDisplay = entry.CorrelationId.Length > 8 ? entry.CorrelationId[..8] + "..." : entry.CorrelationId;
                sb.Append($" [{idDisplay}]");
            }

            sb.Append($" {entry.Message}");

            if (!string.IsNullOrEmpty(entry.HttpMethod) && !string.IsNullOrEmpty(entry.RequestPath))
            {
                sb.Append($" {entry.HttpMethod} {entry.RequestPath}");
                if (entry.StatusCode.HasValue)
                    sb.Append($" {entry.StatusCode.Value}");
                if (entry.ResponseTime.HasValue)
                    sb.Append($" ({entry.ResponseTime}ms)");
            }

            if (!string.IsNullOrEmpty(entry.UserId) || !string.IsNullOrEmpty(entry.UserEmail))
            {
                sb.Append($" User: {entry.UserEmail ?? entry.UserId}");
            }

            if (!string.IsNullOrEmpty(entry.IPAddress))
            {
                sb.Append($" IP: {entry.IPAddress}");
            }

            // Context info
            if (entry.Meta != null)
            {
                if (entry.Meta.TryGetValue("requestId", out var requestId))
                {
                    sb.Append($" ReqId: {requestId}");
                }
                if (entry.Meta.TryGetValue("connectionId", out var connectionId))
                {
                    sb.Append($" ConnId: {connectionId}");
                }
            }

            if (entry.Exception != null)
            {
                sb.AppendLine();
                sb.Append($"  Exception: {entry.Exception.GetType().Name}: {entry.Exception.Message}");
            }

            if (entry.Meta != null && entry.Meta.Any())
            {
                var relevantMeta = entry.Meta.Where(kvp => 
                    !new[] { "requestId", "connectionId", "traceId", "spanId" }.Contains(kvp.Key))
                    .ToDictionary(kvp => kvp.Key, kvp => kvp.Value);

                if (relevantMeta.Any())
                {
                    sb.AppendLine();
                    sb.Append("  Meta: ");
                    sb.Append(JsonSerializer.Serialize(relevantMeta, new JsonSerializerOptions { WriteIndented = false }));
                }
            }

            return sb.ToString();
        }

        public static string FormatJson(WinstonLogEntry entry)
        {
            var logObject = new Dictionary<string, object?>
            {
                ["timestamp"] = entry.Timestamp.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
                ["level"] = entry.Level.ToString().ToLower(),
                ["message"] = entry.Message
            };

            if (!string.IsNullOrEmpty(entry.Service))
                logObject["service"] = entry.Service;

            if (!string.IsNullOrEmpty(entry.Label))
                logObject["label"] = entry.Label;

            if (!string.IsNullOrEmpty(entry.CorrelationId))
                logObject["correlationId"] = entry.CorrelationId;

            if (!string.IsNullOrEmpty(entry.UserId))
                logObject["userId"] = entry.UserId;

            if (!string.IsNullOrEmpty(entry.UserEmail))
                logObject["userEmail"] = entry.UserEmail;

            if (!string.IsNullOrEmpty(entry.IPAddress))
                logObject["ipAddress"] = entry.IPAddress;

            if (!string.IsNullOrEmpty(entry.UserAgent))
                logObject["userAgent"] = entry.UserAgent;

            if (!string.IsNullOrEmpty(entry.HttpMethod))
                logObject["method"] = entry.HttpMethod;

            if (!string.IsNullOrEmpty(entry.RequestPath))
                logObject["path"] = entry.RequestPath;

            if (entry.StatusCode.HasValue)
                logObject["statusCode"] = entry.StatusCode.Value;

            if (entry.ResponseTime.HasValue)
                logObject["responseTime"] = entry.ResponseTime.Value;

            if (entry.Exception != null)
            {
                logObject["error"] = new
                {
                    type = entry.Exception.GetType().Name,
                    message = entry.Exception.Message,
                    stackTrace = entry.Exception.StackTrace
                };
            }

            if (entry.Meta != null && entry.Meta.Any())
            {
                // Incluir toda la metadata, incluyendo información de contexto de ASP.NET Core
                foreach (var kvp in entry.Meta)
                {
                    logObject[kvp.Key] = kvp.Value;
                }
            }

            return JsonSerializer.Serialize(logObject, new JsonSerializerOptions 
            { 
                WriteIndented = false,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });
        }

        private static string GetAnsiColor(ConsoleColor color)
        {
            return color switch
            {
                ConsoleColor.Black => "\u001b[30m",
                ConsoleColor.Red => "\u001b[31m",
                ConsoleColor.Green => "\u001b[32m",
                ConsoleColor.Yellow => "\u001b[33m",
                ConsoleColor.Blue => "\u001b[34m",
                ConsoleColor.Magenta => "\u001b[35m",
                ConsoleColor.Cyan => "\u001b[36m",
                ConsoleColor.White => "\u001b[37m",
                ConsoleColor.Gray => "\u001b[90m",
                ConsoleColor.DarkRed => "\u001b[91m",
                ConsoleColor.DarkGreen => "\u001b[92m",
                ConsoleColor.DarkYellow => "\u001b[93m",
                ConsoleColor.DarkBlue => "\u001b[94m",
                ConsoleColor.DarkMagenta => "\u001b[95m",
                ConsoleColor.DarkCyan => "\u001b[96m",
                ConsoleColor.DarkGray => "\u001b[97m",
                _ => "\u001b[0m"
            };
        }

        private static string GetStatusCodeColor(int statusCode)
        {
            return statusCode switch
            {
                >= 200 and < 300 => "\u001b[92m", // Green
                >= 300 and < 400 => "\u001b[93m", // Yellow
                >= 400 and < 500 => "\u001b[91m", // Red
                >= 500 => "\u001b[95m", // Magenta
                _ => "\u001b[90m" // Gray
            };
        }
    }
}