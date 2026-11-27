using Microsoft.EntityFrameworkCore;

namespace Elsa.Extensions.Drools.Persistence.EFCore;

public class EfCoreDecisionStore(IDbContextFactory<DroolsDecisionsDbContext> dbContextFactory) : IDecisionStore
{
    public async Task<IEnumerable<DecisionVersionSummary>> ListVersionsAsync(string key, CancellationToken cancellationToken = default)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await db.DecisionVersions
            .Where(x => x.DecisionKey == key)
            .OrderByDescending(x => x.Version)
            .Select(x => new DecisionVersionSummary(x.Id, x.DecisionKey, x.Version, x.Comment, x.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<DecisionRecord?> GetVersionAsync(string key, int version, CancellationToken cancellationToken = default)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var v = await db.DecisionVersions
            .FirstOrDefaultAsync(x => x.DecisionKey == key && x.Version == version, cancellationToken);
        if (v is null) return null;
        return new DecisionRecord(key, key, null, v.Content, v.CreatedAt);
    }

    public async Task SaveVersionAsync(string key, string content, string? comment, CancellationToken cancellationToken = default)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var nextVersion = await db.DecisionVersions
            .Where(x => x.DecisionKey == key)
            .Select(x => (int?)x.Version)
            .MaxAsync(cancellationToken) ?? 0;

        db.DecisionVersions.Add(new DecisionVersionEntity
        {
            DecisionKey = key,
            Version = nextVersion + 1,
            Content = content,
            Comment = comment,
            CreatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);
    }
}
