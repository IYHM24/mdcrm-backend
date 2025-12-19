using System.Diagnostics;
using System.Security.Claims;
using System.Text;
using System.Collections.Concurrent;
using Backend.Logging;

namespace Backend.Middlewares
{
    public class SecurityLoggingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IWinstonLogger _logger;
        
        // Para detección de ataques de fuerza bruta
        private static readonly ConcurrentDictionary<string, List<DateTime>> _loginAttempts = new();
        private static readonly ConcurrentDictionary<string, DateTime> _blockedIPs = new();
        
        private const int MAX_LOGIN_ATTEMPTS = 5;
        private const int LOGIN_WINDOW_MINUTES = 15;
        private const int BLOCK_DURATION_MINUTES = 30;

        public SecurityLoggingMiddleware(RequestDelegate next, IWinstonLogger logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var clientIP = GetClientIP(context);
            var correlationId = Guid.NewGuid().ToString();
            
            var contextLogger = _logger
                .WithContext(correlationId, GetUserId(context), GetUserEmail(context))
                .WithHttp(context.Request.Method, context.Request.Path.Value ?? "", clientIP, GetUserAgent(context));
            
            context.Items["CorrelationId"] = correlationId;

            if (IsIPBlocked(clientIP))
            {
                contextLogger.LogSecurityEvent("IP_BLOCKED", $"Blocked IP {clientIP} attempted access", context);
                context.Response.StatusCode = 429;
                await context.Response.WriteAsync("Too many requests. IP temporarily blocked.");
                return;
            }

            var stopwatch = Stopwatch.StartNew();

            try
            {
                contextLogger.Info($"?? Request: {context.Request.Method} {context.Request.Path}");

                await _next(context);
                stopwatch.Stop();

                var statusIcon = GetStatusIcon(context.Response.StatusCode);
                contextLogger.Info($"{statusIcon} Response: {context.Request.Method} {context.Request.Path} {context.Response.StatusCode} ({stopwatch.ElapsedMilliseconds}ms)");

                await AnalyzeBruteForcePatterns(contextLogger, context, clientIP);
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                contextLogger.Error($"Request failed: {context.Request.Method} {context.Request.Path}", ex);
                throw;
            }
        }

        private async Task AnalyzeBruteForcePatterns(IWinstonLogger logger, HttpContext context, string clientIP)
        {
            if (IsLoginEndpoint(context.Request.Path.Value) && IsFailedLogin(context.Response.StatusCode))
            {
                RecordLoginAttempt(clientIP);
                var attempts = GetRecentLoginAttempts(clientIP);
                
                logger.LogSecurityEvent("FAILED_LOGIN", $"Failed login attempt #{attempts.Count}", context);

                if (attempts.Count >= MAX_LOGIN_ATTEMPTS)
                {
                    BlockIP(clientIP);
                    logger.Error($"?? BRUTE FORCE: IP {clientIP} blocked after {attempts.Count} attempts");
                }
            }
        }

        private bool IsIPBlocked(string clientIP)
        {
            if (_blockedIPs.TryGetValue(clientIP, out var blockTime))
            {
                if (DateTime.UtcNow.Subtract(blockTime).TotalMinutes < BLOCK_DURATION_MINUTES)
                    return true;
                else
                    _blockedIPs.TryRemove(clientIP, out _);
            }
            return false;
        }

        private bool IsLoginEndpoint(string? path) => 
            !string.IsNullOrEmpty(path) && path.Contains("/api/auth/login", StringComparison.OrdinalIgnoreCase);

        private bool IsFailedLogin(int statusCode) => statusCode == 401 || statusCode == 403;

        private void RecordLoginAttempt(string clientIP)
        {
            var now = DateTime.UtcNow;
            _loginAttempts.AddOrUpdate(clientIP, new List<DateTime> { now }, (key, attempts) =>
            {
                lock (attempts)
                {
                    attempts.Add(now);
                    return attempts;
                }
            });
        }

        private List<DateTime> GetRecentLoginAttempts(string clientIP)
        {
            if (!_loginAttempts.TryGetValue(clientIP, out var attempts))
                return new List<DateTime>();

            lock (attempts)
            {
                var cutoff = DateTime.UtcNow.AddMinutes(-LOGIN_WINDOW_MINUTES);
                var recentAttempts = attempts.Where(a => a > cutoff).ToList();
                attempts.Clear();
                attempts.AddRange(recentAttempts);
                return recentAttempts;
            }
        }

        private void BlockIP(string clientIP)
        {
            _blockedIPs.TryAdd(clientIP, DateTime.UtcNow);
            _loginAttempts.TryRemove(clientIP, out _);
        }

        private string GetStatusIcon(int statusCode) => statusCode switch
        {
            >= 200 and < 300 => "?",
            >= 300 and < 400 => "??", 
            >= 400 and < 500 => "??",
            >= 500 => "?",
            _ => "?"
        };

        private string GetClientIP(HttpContext context)
        {
            var forwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
            if (!string.IsNullOrEmpty(forwardedFor))
                return forwardedFor.Split(',')[0].Trim();

            var realIP = context.Request.Headers["X-Real-IP"].FirstOrDefault();
            if (!string.IsNullOrEmpty(realIP))
                return realIP;

            return context.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
        }

        private string? GetUserId(HttpContext context) => 
            context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        private string? GetUserEmail(HttpContext context) => 
            context.User?.FindFirst(ClaimTypes.Email)?.Value;

        private string? GetUserAgent(HttpContext context) => 
            context.Request.Headers["User-Agent"].FirstOrDefault();

        public static void CleanupOldData()
        {
            var cutoffLogin = DateTime.UtcNow.AddMinutes(-LOGIN_WINDOW_MINUTES * 2);
            var cutoffBlocked = DateTime.UtcNow.AddMinutes(-BLOCK_DURATION_MINUTES);

            foreach (var kvp in _loginAttempts.ToList())
            {
                lock (kvp.Value)
                {
                    kvp.Value.RemoveAll(attempt => attempt < cutoffLogin);
                    if (!kvp.Value.Any())
                        _loginAttempts.TryRemove(kvp.Key, out _);
                }
            }

            foreach (var kvp in _blockedIPs.ToList())
            {
                if (kvp.Value < cutoffBlocked)
                    _blockedIPs.TryRemove(kvp.Key, out _);
            }
        }

        public static object GetSecurityStats() => new
        {
            CurrentBlockedIPs = _blockedIPs.Count,
            ActiveLoginAttemptIPs = _loginAttempts.Count,
            TotalLoginAttempts = _loginAttempts.Values.Sum(attempts => attempts.Count),
            BlockedIPsList = _blockedIPs.Keys.ToArray()
        };
    }

    public static class SecurityLoggingMiddlewareExtensions
    {
        public static IApplicationBuilder UseSecurityLogging(this IApplicationBuilder builder)
        {
            return builder.UseMiddleware<SecurityLoggingMiddleware>();
        }
    }
}