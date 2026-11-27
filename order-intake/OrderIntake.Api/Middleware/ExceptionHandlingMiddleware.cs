using System.Net;
using System.Text.Json;

namespace OrderIntake.Api.Middleware;

/// <summary>
/// Global exception handler — catches unhandled exceptions and returns a consistent
/// error response instead of ASP.NET's default developer-exception page.
///
/// Design:
///   - Business exceptions (ValidationException, NotFoundException) → 400/404 with detail
///   - Everything else → 500 with a correlation ID (details logged server-side only)
///   - Never leak stack traces to the client in production
/// </summary>
public class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (NcsValidationException ex)
        {
            logger.LogWarning("Validation error: {Message}", ex.Message);
            await WriteErrorResponse(context, HttpStatusCode.BadRequest, "Validation Error", ex.Message);
        }
        catch (NcsNotFoundException ex)
        {
            logger.LogWarning("Not found: {Message}", ex.Message);
            await WriteErrorResponse(context, HttpStatusCode.NotFound, "Not Found", ex.Message);
        }
        catch (NcsBusinessRuleException ex)
        {
            logger.LogWarning("Business rule violation: Rule={RuleCode} Message={Message}",
                ex.RuleCode, ex.Message);
            await WriteErrorResponse(context, HttpStatusCode.UnprocessableEntity,
                "Business Rule Violation", ex.Message, new { ruleCode = ex.RuleCode });
        }
        catch (Exception ex)
        {
            var correlationId = Guid.NewGuid().ToString()[..8];
            logger.LogError(ex, "Unhandled exception. CorrelationId={CorrelationId} Path={Path}",
                correlationId, context.Request.Path);
            await WriteErrorResponse(context, HttpStatusCode.InternalServerError,
                "Internal Server Error",
                $"An unexpected error occurred. Reference ID: {correlationId}");
        }
    }

    private static async Task WriteErrorResponse(
        HttpContext context, HttpStatusCode status, string title, string detail,
        object? extra = null)
    {
        context.Response.StatusCode = (int)status;
        context.Response.ContentType = "application/json";

        var body = new Dictionary<string, object?>
        {
            ["status"] = (int)status,
            ["title"] = title,
            ["detail"] = detail,
            ["traceId"] = context.TraceIdentifier
        };

        if (extra is not null)
            body["extra"] = extra;

        await context.Response.WriteAsync(JsonSerializer.Serialize(body,
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
    }
}

// ── Custom exception types ────────────────────────────────────────────────────

/// <summary>Thrown when a requested resource does not exist.</summary>
public class NcsNotFoundException(string message) : Exception(message);

/// <summary>Thrown for bad input that fails business validation.</summary>
public class NcsValidationException(string message) : Exception(message);

/// <summary>
/// Thrown when an action violates a documented NCS business rule.
/// RuleCode matches the rule numbers in the business requirements (e.g. "RULE-7", "RULE-33").
/// </summary>
public class NcsBusinessRuleException(string ruleCode, string message) : Exception(message)
{
    public string RuleCode { get; } = ruleCode;
}
