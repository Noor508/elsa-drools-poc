namespace OrderIntake.Api.Models;

public class TitleSearch
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public SearchType SearchType { get; set; }
    public SearchStatus Status { get; set; } = SearchStatus.Ordered;
    public string? SearchProvider { get; set; }
    public string? SearchReferenceNumber { get; set; }
    public string? Notes { get; set; }
    public DateTime OrderedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReceivedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }

    public Order Order { get; set; } = null!;
    public ICollection<SearchDocument> Documents { get; set; } = [];
}

public class SearchDocument
{
    public long Id { get; set; }
    public long TitleSearchId { get; set; }
    public string DocumentType { get; set; } = string.Empty;
    public DateOnly? DocumentDate { get; set; }
    public string? Grantor { get; set; }
    public string? Grantee { get; set; }
    public string? RecordedBook { get; set; }
    public string? RecordedPage { get; set; }
    public string? InstrumentNumber { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public TitleSearch TitleSearch { get; set; } = null!;
}
