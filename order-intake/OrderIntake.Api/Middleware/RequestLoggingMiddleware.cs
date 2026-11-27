using System.Diagnostics;

namespace OrderIntake.Api.Middleware;

/// <summary>
/// Logs every inbound HTTP request and its response status + elapsed time.
/// Serilog enriches these with correlation IDs, user info, etc. via structured logging.
///
/// Sensitive paths (auth endpoints) suppress request body logging to avoid credential leakage.
/// </summary>
public class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
{
    private static readonly HashSet<string> _sensitivePathPrefixes = new(StringComparer.OrdinalIgnoreCase)
    {
        "/api/auth/login",
        "/api/auth/refresh"
    };

    public async Task InvokeAsync(HttpContext context)
    {
        var sw = Stopwatch.StartNew();
        var isSensitive = _sensitivePathPrefixes.Any(p =>
            context.Request.Path.StartsWithSegments(p, StringComparison.OrdinalIgnoreCase));

        try
        {
            await next(context);
        }
        finally
        {
            sw.Stop();
            var user = context.User?.Identity?.Name ?? "anonymous";
            var statusCode = context.Response.StatusCode;

            // Log at Warning level for 4xx/5xx; Information for 2xx/3xx
            var level = statusCode >= 400
                ? (statusCode >= 500 ? LogLevel.Error : LogLevel.Warning)
                : LogLevel.Information;

            logger.Log(level,
                "HTTP {Method} {Path} responded {StatusCode} in {ElapsedMs}ms | User: {User}",
                context.Request.Method,
                isSensitive ? "[REDACTED]" : context.Request.Path.Value,
                statusCode,
                sw.ElapsedMilliseconds,
                user);
        }
    }
}
