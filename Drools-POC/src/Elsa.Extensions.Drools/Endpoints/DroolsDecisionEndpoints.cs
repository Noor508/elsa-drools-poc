using System.Text.RegularExpressions;
using System.Xml;
using Elsa.Extensions.Drools.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Elsa.Extensions.Drools.Endpoints;

// Marker class for ILogger<T> — static classes cannot be type arguments.
internal sealed class DroolsEndpointLog { }

public record SaveDecisionRequest(string Key, string Name, string? Description, string Content, string? Comment = null);

public static class DroolsDecisionEndpoints
{
    // Only alphanumeric, hyphens and underscores — prevents path traversal attacks.
    private static readonly Regex SafeKeyRegex = new(@"^[a-zA-Z0-9_-]+$", RegexOptions.Compiled);

    public static IEndpointRouteBuilder MapDroolsDecisionEndpoints(
        this IEndpointRouteBuilder endpoints,
        string routePrefix = "elsa/api")
    {
        var group = endpoints.MapGroup($"/{routePrefix.Trim('/')}/drools/decisions");

        // GET / — list all decisions by scanning /dmn-files/ directory.
        group.MapGet("/", (IConfiguration config) =>
        {
            var sharedPath = GetSharedPath(config);
            if (sharedPath is null || !Directory.Exists(sharedPath))
                return Results.Ok(Array.Empty<DecisionSummary>());

            var summaries = Directory.GetFiles(sharedPath, "*.dmn")
                .Select(path => new DecisionSummary(
                    Key: Path.GetFileNameWithoutExtension(path),
                    Name: Path.GetFileNameWithoutExtension(path),
                    Description: null,
                    UpdatedAt: new DateTimeOffset(File.GetLastWriteTimeUtc(path), TimeSpan.Zero)))
                .OrderBy(x => x.Key)
                .ToList();

            return Results.Ok(summaries);
        });

        // GET /{key} — read full DMN content directly from /dmn-files/{key}.dmn.
        group.MapGet("/{key}", async (string key, IConfiguration config, CancellationToken ct) =>
        {
            if (!SafeKeyRegex.IsMatch(key))
                return Results.BadRequest("Key contains invalid characters.");

            var filePath = GetDmnFilePath(config, key);
            if (filePath is null || !File.Exists(filePath))
                return Results.NotFound();

            var content = await File.ReadAllTextAsync(filePath, ct);
            var updatedAt = new DateTimeOffset(File.GetLastWriteTimeUtc(filePath), TimeSpan.Zero);
            return Results.Ok(new DecisionRecord(key, key, null, content, updatedAt));
        });

        // GET /{key}/versions — list version history (newest first).
        group.MapGet("/{key}/versions", async (string key, IDecisionStore store, CancellationToken ct) =>
            Results.Ok(await store.ListVersionsAsync(key, ct)));

        // GET /{key}/versions/{version} — get a specific version's DMN content.
        group.MapGet("/{key}/versions/{version:int}", async (string key, int version, IDecisionStore store, CancellationToken ct) =>
        {
            var record = await store.GetVersionAsync(key, version, ct);
            return record is null ? Results.NotFound() : Results.Ok(record);
        });

        // POST / — create a new decision: write to /dmn-files/ then save version.
        group.MapPost("/", async (
            SaveDecisionRequest request,
            IDecisionStore store,
            IConfiguration config,
            ILogger<DroolsEndpointLog> logger,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Key) || !SafeKeyRegex.IsMatch(request.Key))
                return Results.BadRequest("Key must contain only letters, digits, hyphens and underscores.");

            if (!IsValidXml(request.Content))
                return Results.BadRequest("Content must be valid XML (DMN format).");

            var filePath = GetDmnFilePath(config, request.Key);
            if (filePath is not null && File.Exists(filePath))
                return Results.Conflict($"A decision with key '{request.Key}' already exists.");

            await WriteDmnFileAtomicAsync(request.Key, request.Content, config, logger, ct);
            await TrySaveVersionAsync(store, request.Key, request.Content, request.Comment ?? "Initial version", logger, ct);
            await NotifyKogitoReloadAsync(config, logger);

            var record = new DecisionRecord(request.Key, request.Key, request.Description, request.Content, DateTimeOffset.UtcNow);
            return Results.Created($"/{routePrefix.Trim('/')}/drools/decisions/{request.Key}", record);
        });

        // PUT /{key} — update an existing decision: write file + save version.
        group.MapPut("/{key}", async (
            string key,
            SaveDecisionRequest request,
            IDecisionStore store,
            IConfiguration config,
            ILogger<DroolsEndpointLog> logger,
            CancellationToken ct) =>
        {
            if (!SafeKeyRegex.IsMatch(key))
                return Results.BadRequest("Key contains invalid characters.");

            if (!IsValidXml(request.Content))
                return Results.BadRequest("Content must be valid XML (DMN format).");

            var filePath = GetDmnFilePath(config, key);
            if (filePath is null || !File.Exists(filePath))
                return Results.NotFound();

            await WriteDmnFileAtomicAsync(key, request.Content, config, logger, ct);
            await TrySaveVersionAsync(store, key, request.Content, request.Comment, logger, ct);
            await NotifyKogitoReloadAsync(config, logger);

            var record = new DecisionRecord(key, key, request.Description, request.Content, DateTimeOffset.UtcNow);
            return Results.Ok(record);
        });

        // PUT /{key}/rollback/{version} — restore a previous version from DB.
        group.MapPut("/{key}/rollback/{version:int}", async (
            string key,
            int version,
            IDecisionStore store,
            IConfiguration config,
            ILogger<DroolsEndpointLog> logger,
            CancellationToken ct) =>
        {
            if (!SafeKeyRegex.IsMatch(key))
                return Results.BadRequest("Key contains invalid characters.");

            var filePath = GetDmnFilePath(config, key);
            if (filePath is null || !File.Exists(filePath))
                return Results.NotFound("Decision file not found.");

            var targetVersion = await store.GetVersionAsync(key, version, ct);
            if (targetVersion is null)
                return Results.NotFound($"Version {version} not found.");

            await WriteDmnFileAtomicAsync(key, targetVersion.Content, config, logger, ct);
            await TrySaveVersionAsync(store, key, targetVersion.Content, $"Rolled back to v{version}", logger, ct);
            await NotifyKogitoReloadAsync(config, logger);

            var record = new DecisionRecord(key, key, null, targetVersion.Content, DateTimeOffset.UtcNow);
            return Results.Ok(record);
        });

        // DELETE /{key} — remove the DMN file. Version history in DB is preserved.
        group.MapDelete("/{key}", (string key, IConfiguration config, ILogger<DroolsEndpointLog> logger) =>
        {
            if (!SafeKeyRegex.IsMatch(key))
                return Results.BadRequest("Key contains invalid characters.");

            var filePath = GetDmnFilePath(config, key);
            if (filePath is null || !File.Exists(filePath))
                return Results.NotFound();

            try
            {
                File.Delete(filePath);
                logger.LogInformation("DMN file deleted: {Path}", filePath);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to delete DMN file for key {Key}", key);
                return Results.Problem("Failed to delete DMN file.");
            }

            return Results.NoContent();
        });

        return endpoints;
    }

    // Write DMN XML atomically: write temp file first, then rename.
    // File.Move is atomic on NTFS and ext4 — no partial-write state is ever visible.
    // If the write fails, the temp file is cleaned up and the existing file is unaffected.
    private static async Task WriteDmnFileAtomicAsync(
        string key, string content, IConfiguration config, ILogger logger, CancellationToken ct = default)
    {
        var sharedPath = GetSharedPath(config);
        if (string.IsNullOrWhiteSpace(sharedPath))
        {
            logger.LogWarning("Kogito:DmnSharedPath not configured — DMN file not written to disk.");
            return;
        }

        Directory.CreateDirectory(sharedPath);
        var finalPath = Path.Combine(sharedPath, key + ".dmn");
        var tempPath = finalPath + ".tmp";

        try
        {
            await File.WriteAllTextAsync(tempPath, content, ct);
            File.Move(tempPath, finalPath, overwrite: true);
            logger.LogInformation("DMN file written: {Path}", finalPath);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to write DMN file for key {Key}", key);
            try { if (File.Exists(tempPath)) File.Delete(tempPath); } catch { /* cleanup best-effort */ }
            throw;
        }
    }

    // Save a version record to DB. If this fails after the file is already live,
    // the rule still evaluates correctly — only the version history entry is missing.
    private static async Task TrySaveVersionAsync(
        IDecisionStore store, string key, string content, string? comment, ILogger logger, CancellationToken ct)
    {
        try
        {
            await store.SaveVersionAsync(key, content, comment, ct);
        }
        catch (Exception ex)
        {
            // File is live; only the audit record is missing. Log clearly and continue.
            logger.LogError(ex, "Rule '{Key}' is live but version record could not be saved — manual intervention may be needed.", key);
        }
    }

    // Tells Kogito to reload DMN files from the shared volume (non-fatal if unreachable).
    private static async Task NotifyKogitoReloadAsync(IConfiguration config, ILogger logger)
    {
        var kogitoUrl = config["Kogito:BaseUrl"];
        if (string.IsNullOrWhiteSpace(kogitoUrl)) return;

        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            var response = await client.PostAsync($"{kogitoUrl.TrimEnd('/')}/dmn/reload", null);
            if (!response.IsSuccessStatusCode)
                logger.LogWarning("Kogito reload returned {Status}", response.StatusCode);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not notify Kogito to reload (non-fatal).");
        }
    }

    private static string? GetSharedPath(IConfiguration config) =>
        config["Kogito:DmnSharedPath"];

    private static string? GetDmnFilePath(IConfiguration config, string key)
    {
        var sharedPath = GetSharedPath(config);
        return string.IsNullOrWhiteSpace(sharedPath) ? null : Path.Combine(sharedPath, key + ".dmn");
    }

    private static bool IsValidXml(string content)
    {
        if (string.IsNullOrWhiteSpace(content)) return false;
        try
        {
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,  // XXE protection
                XmlResolver = null
            };
            using var reader = XmlReader.Create(new StringReader(content), settings);
            while (reader.Read()) { }
            return true;
        }
        catch
        {
            return false;
        }
    }
}
