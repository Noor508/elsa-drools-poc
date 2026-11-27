namespace Elsa.Extensions.Drools.Persistence.EFCore;

/// <summary>
/// EF Core entity representing one decision table record in SQLite.
/// The Content column holds the DMN XML (stored for Studio reference display).
/// Kogito uses its own DMN files — this entity is not used for rule evaluation.
/// </summary>
public class DroolsDecisionEntity
{
    public string Key { get; set; } = default!;
    public string Name { get; set; } = default!;
    public string? Description { get; set; }

    /// <summary>DMN XML content — stored for Studio display only. Kogito reads from its own DMN files.</summary>
    public string Content { get; set; } = default!;

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
