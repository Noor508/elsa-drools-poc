namespace Elsa.Extensions.Drools.Persistence;

/// <summary>
/// Stores and retrieves DMN version history only.
/// The authoritative DMN content lives in /dmn-files/ on disk — both Kogito and
/// the Studio UI read directly from there. This store is for audit trail only.
/// </summary>
public interface IDecisionStore
{
    Task<IEnumerable<DecisionVersionSummary>> ListVersionsAsync(string key, CancellationToken cancellationToken = default);
    Task<DecisionRecord?> GetVersionAsync(string key, int version, CancellationToken cancellationToken = default);
    Task SaveVersionAsync(string key, string content, string? comment, CancellationToken cancellationToken = default);
}

public record DecisionSummary(string Key, string Name, string? Description, DateTimeOffset UpdatedAt);
public record DecisionRecord(string Key, string Name, string? Description, string Content, DateTimeOffset UpdatedAt);
public record DecisionVersionSummary(int Id, string DecisionKey, int Version, string? Comment, DateTimeOffset CreatedAt);
