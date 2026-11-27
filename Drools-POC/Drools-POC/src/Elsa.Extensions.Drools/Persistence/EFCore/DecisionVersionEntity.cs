namespace Elsa.Extensions.Drools.Persistence.EFCore;

public class DecisionVersionEntity
{
    public int Id { get; set; }
    public string DecisionKey { get; set; } = default!;
    public int Version { get; set; }
    public string Content { get; set; } = default!;
    public string? Comment { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
