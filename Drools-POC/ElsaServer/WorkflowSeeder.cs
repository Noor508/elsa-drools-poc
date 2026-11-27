using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Elsa.Common;
using Elsa.Workflows.Management;
using Elsa.Workflows.Management.Filters;

namespace ElsaServer;

/// <summary>
/// Auto-imports workflow JSON files from ElsaServer/workflows/ at startup.
///
/// PURPOSE:
///   After the HTTP server is fully ready, reads each *.json file in the workflows/ directory
///   and imports it via Elsa's own REST API. This uses Elsa's own deserializer which handles
///   the polymorphic IActivity type discriminator ("type" field on the root activity).
///
/// IDEMPOTENT:
///   First checks the existing workflow list to skip any that are already imported.
///   Safe to run on every startup — won't duplicate.
///
/// WHY NOT IStartupTask:
///   IStartupTask runs before the HTTP server accepts connections, so calling the Elsa
///   REST API (the only way to safely deserialize IActivity JSON with Elsa's converters)
///   would fail. This BackgroundService waits for ApplicationStarted instead.
/// </summary>
public class WorkflowSeederHostedService(
    IHostApplicationLifetime lifetime,
    IWebHostEnvironment environment,
    IHttpClientFactory httpClientFactory,
    ILogger<WorkflowSeederHostedService> logger) : IHostedService
{
    private Task? _seedTask;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        lifetime.ApplicationStarted.Register(() => _seedTask = SeedWorkflowsAsync());
        return Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_seedTask is not null)
            await Task.WhenAny(_seedTask, Task.Delay(10_000, cancellationToken));
    }

    private async Task SeedWorkflowsAsync()
    {
        try
        {
            var workflowsDir = Path.Combine(environment.ContentRootPath, "workflows");
            if (!Directory.Exists(workflowsDir))
            {
                logger.LogDebug("WorkflowSeeder: no workflows/ directory at {Path}", workflowsDir);
                return;
            }

            var jsonFiles = Directory.GetFiles(workflowsDir, "*.json");
            logger.LogInformation("WorkflowSeeder: found {Count} JSON file(s) in {Dir}", jsonFiles.Length, workflowsDir);

            if (jsonFiles.Length == 0) return;

            // Small delay so HTTP middleware is fully warmed up after ApplicationStarted fires.
            await Task.Delay(TimeSpan.FromSeconds(2));

            var elsaBase = "http://localhost:5115";
            var http = httpClientFactory.CreateClient();

            // Authenticate with Elsa.
            var token = await GetElsaTokenAsync(http, elsaBase);
            if (token is null)
            {
                logger.LogWarning("WorkflowSeeder: cannot authenticate with Elsa — skipping seed.");
                return;
            }

            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Get already-imported definition IDs so we can skip them.
            var existingIds = await GetExistingDefinitionIdsAsync(http, elsaBase);
            logger.LogInformation("WorkflowSeeder: {Existing} workflow(s) already in Elsa", existingIds.Count);

            foreach (var filePath in jsonFiles)
            {
                await SeedFileAsync(http, elsaBase, filePath, existingIds);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "WorkflowSeeder: unexpected error during seeding");
        }
    }

    private async Task<string?> GetElsaTokenAsync(HttpClient http, string elsaBase)
    {
        try
        {
            var body = JsonSerializer.Serialize(new { username = "admin", password = "Admin1234!" });
            var resp = await http.PostAsync($"{elsaBase}/elsa/api/identity/login",
                new StringContent(body, Encoding.UTF8, "application/json"));

            if (!resp.IsSuccessStatusCode) return null;

            var json = await resp.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.TryGetProperty("accessToken", out var tok) ? tok.GetString() : null;
        }
        catch
        {
            return null;
        }
    }

    private async Task<HashSet<string>> GetExistingDefinitionIdsAsync(HttpClient http, string elsaBase)
    {
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var resp = await http.GetStringAsync($"{elsaBase}/elsa/api/workflow-definitions?page=1&pageSize=1000");
            using var doc = JsonDocument.Parse(resp);
            if (doc.RootElement.TryGetProperty("items", out var items))
            {
                foreach (var item in items.EnumerateArray())
                {
                    if (item.TryGetProperty("definitionId", out var id))
                        ids.Add(id.GetString() ?? "");
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "WorkflowSeeder: could not list existing workflows");
        }
        return ids;
    }

    private async Task SeedFileAsync(HttpClient http, string elsaBase, string filePath, HashSet<string> existingIds)
    {
        var fileName = Path.GetFileName(filePath);
        try
        {
            var json = await File.ReadAllTextAsync(filePath);
            using var doc = JsonDocument.Parse(json);

            if (!doc.RootElement.TryGetProperty("definitionId", out var defIdEl))
            {
                logger.LogWarning("WorkflowSeeder: {File} has no definitionId — skipping.", fileName);
                return;
            }

            var definitionId = defIdEl.GetString() ?? "";
            if (existingIds.Contains(definitionId))
            {
                logger.LogDebug("WorkflowSeeder: '{Id}' already imported — skipping.", definitionId);
                return;
            }

            // Import via Elsa's REST API — uses Elsa's own JSON converters for IActivity.
            var importResp = await http.PostAsync(
                $"{elsaBase}/elsa/api/workflow-definitions/import",
                new StringContent(json, Encoding.UTF8, "application/json"));

            if (!importResp.IsSuccessStatusCode)
            {
                var errBody = await importResp.Content.ReadAsStringAsync();
                logger.LogWarning("WorkflowSeeder: import of {File} returned HTTP {Status}: {Body}",
                    fileName, (int)importResp.StatusCode, errBody[..Math.Min(500, errBody.Length)]);
                return;
            }

            logger.LogInformation("WorkflowSeeder: imported '{File}' ({Id})", fileName, definitionId);

            // Publish so it shows as Published in Studio (not Draft).
            var publishResp = await http.PostAsync(
                $"{elsaBase}/elsa/api/workflow-definitions/{definitionId}/publish",
                new StringContent("{}", Encoding.UTF8, "application/json"));

            if (publishResp.IsSuccessStatusCode)
                logger.LogInformation("WorkflowSeeder: published '{Id}'", definitionId);
            else
                logger.LogWarning("WorkflowSeeder: publish '{Id}' returned HTTP {Status}", definitionId, (int)publishResp.StatusCode);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "WorkflowSeeder: failed to seed {File} — skipping.", fileName);
        }
    }
}

/// <summary>
/// No-op startup task kept for backward compatibility — the real seeding is done by WorkflowSeederHostedService.
/// </summary>
public class WorkflowSeederStartupTask : IStartupTask
{
    public Task ExecuteAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
