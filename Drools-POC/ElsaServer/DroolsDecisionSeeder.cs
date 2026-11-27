using Elsa.Common;
using Elsa.Extensions.Drools.Persistence;
using Elsa.Extensions.Drools.Persistence.EFCore;
using Microsoft.EntityFrameworkCore;

namespace ElsaServer;

/// <summary>
/// Seeds initial DMN files and version records on first run.
///
/// PURPOSE:
///   On first startup, copies each .dmn seed file from ElsaServer/decisions/ to the
///   shared DmnSharedPath (/dmn-files in Docker, dmn-files/ in dev) so Kogito can read them.
///   Also creates an initial version record in SQLite for each seeded file.
///
/// IDEMPOTENT:
///   If the target .dmn file already exists, the copy is skipped.
///   If version records already exist for a key, the version seed is skipped.
///   Safe to run on every startup.
/// </summary>
public class DroolsDecisionSeederStartupTask(
    IDbContextFactory<DroolsDecisionsDbContext> dbContextFactory,
    IDecisionStore decisionStore,
    IConfiguration configuration,
    IWebHostEnvironment environment,
    ILogger<DroolsDecisionSeederStartupTask> logger) : IStartupTask
{
    // Seed files to copy from ElsaServer/decisions/ → DmnSharedPath/
    private static readonly (string Key, string FileName)[] SeedDecisions =
    [
        ("DiscountTable",      "DiscountTable.dmn"),
        ("greeting",           "greeting.dmn"),
        ("ProductEligibility", "ProductEligibility.dmn"),
        ("OrderValidation",    "OrderValidation.dmn")
    ];

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        // Run EF migrations first (creates DecisionVersions table if not present).
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        await dbContext.Database.MigrateAsync(cancellationToken);

        var sharedPath = configuration["Kogito:DmnSharedPath"];
        if (string.IsNullOrWhiteSpace(sharedPath))
        {
            logger.LogWarning("Kogito:DmnSharedPath not configured — skipping DMN seed.");
            return;
        }

        Directory.CreateDirectory(sharedPath);

        foreach (var seed in SeedDecisions)
        {
            var seedSourcePath = Path.Combine(environment.ContentRootPath, "decisions", seed.FileName);
            if (!File.Exists(seedSourcePath))
            {
                logger.LogDebug("Seed file not found, skipping: {Path}", seedSourcePath);
                continue;
            }

            var targetPath = Path.Combine(sharedPath, seed.FileName);

            // Copy .dmn to shared path only if it doesn't already exist.
            if (!File.Exists(targetPath))
            {
                File.Copy(seedSourcePath, targetPath);
                logger.LogInformation("Seeded DMN file: {Path}", targetPath);
            }

            // Create initial version record only if none exist for this key.
            var existingVersions = await decisionStore.ListVersionsAsync(seed.Key, cancellationToken);
            if (!existingVersions.Any())
            {
                var content = await File.ReadAllTextAsync(targetPath, cancellationToken);
                await decisionStore.SaveVersionAsync(seed.Key, content, "Initial version (seeded)", cancellationToken);
                logger.LogInformation("Seeded version record for: {Key}", seed.Key);
            }
        }
    }
}
