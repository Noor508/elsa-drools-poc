using Refit;

namespace Elsa.Extensions.Drools.Studio.Services;

public interface IDroolsDecisionsApi
{
    [Get("/drools/decisions")]
    Task<ICollection<DroolsDecisionSummary>> ListAsync(CancellationToken cancellationToken = default);

    [Get("/drools/decisions/{key}")]
    Task<DroolsDecisionRecord> GetAsync(string key, CancellationToken cancellationToken = default);

    [Post("/drools/decisions")]
    Task<DroolsDecisionRecord> CreateAsync([Body] SaveDroolsDecisionRequest request, CancellationToken cancellationToken = default);

    [Put("/drools/decisions/{key}")]
    Task<DroolsDecisionRecord> UpdateAsync(string key, [Body] SaveDroolsDecisionRequest request, CancellationToken cancellationToken = default);

    [Delete("/drools/decisions/{key}")]
    Task DeleteAsync(string key, CancellationToken cancellationToken = default);

    [Get("/drools/decisions/{key}/versions")]
    Task<ICollection<DroolsDecisionVersionSummary>> ListVersionsAsync(string key, CancellationToken cancellationToken = default);

    [Get("/drools/decisions/{key}/versions/{version}")]
    Task<DroolsDecisionRecord> GetVersionAsync(string key, int version, CancellationToken cancellationToken = default);

    [Put("/drools/decisions/{key}/rollback/{version}")]
    Task<DroolsDecisionRecord> RollbackAsync(string key, int version, CancellationToken cancellationToken = default);
}

public record DroolsDecisionSummary(string Key, string Name, string? Description, DateTimeOffset UpdatedAt);
public record DroolsDecisionRecord(string Key, string Name, string? Description, string Content, DateTimeOffset UpdatedAt);
public record SaveDroolsDecisionRequest(string Key, string Name, string? Description, string Content, string? Comment = null);
public record DroolsDecisionVersionSummary(int Id, string DecisionKey, int Version, string? Comment, DateTimeOffset CreatedAt);
