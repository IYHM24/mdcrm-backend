using System.Text.Json;

namespace Backend.Logging
{
    public enum WinstonLogLevel
    {
        Error = 0,
        Warn = 1,
        Info = 2,
        Http = 3,
        Verbose = 4,
        Debug = 5,
        Silly = 6
    }

    public class WinstonLogEntry
    {
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public WinstonLogLevel Level { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? Label { get; set; }
        public string? Service { get; set; }
        public Dictionary<string, object>? Meta { get; set; }
        public Exception? Exception { get; set; }
        public string? CorrelationId { get; set; }
        public string? UserId { get; set; }
        public string? UserEmail { get; set; }
        public string? IPAddress { get; set; }
        public string? UserAgent { get; set; }
        public string? RequestPath { get; set; }
        public string? HttpMethod { get; set; }
        public int? StatusCode { get; set; }
        public long? ResponseTime { get; set; }
    }

    public interface IWinstonLogger
    {
        void Error(string message, Exception? exception = null, object? meta = null);
        void Warn(string message, object? meta = null);
        void Info(string message, object? meta = null);
        void Http(string message, object? meta = null);
        void Verbose(string message, object? meta = null);
        void Debug(string message, object? meta = null);
        void Silly(string message, object? meta = null);
        void Log(WinstonLogLevel level, string message, Exception? exception = null, object? meta = null);
        IWinstonLogger WithContext(string correlationId, string? userId = null, string? userEmail = null);
        IWinstonLogger WithHttp(string method, string path, string? ipAddress = null, string? userAgent = null);
    }
}