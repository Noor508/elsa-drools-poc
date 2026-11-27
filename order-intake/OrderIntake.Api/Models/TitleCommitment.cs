namespace OrderIntake.Api.Models;

public class TitleCommitment
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public CommitmentStatus Status { get; set; } = CommitmentStatus.Draft;

    // Schedule A fields
    public string? CommitmentNumber { get; set; }
    public DateTime EffectiveDate { get; set; } = DateTime.UtcNow;
    public decimal? InsuredAmount { get; set; }
    public string? ProposedInsured { get; set; }       // buyer / lender name
    public string? VestingAfterClosing { get; set; }   // how title will vest
    public string? LegalDescription { get; set; }

    // Delivery
    public string? IssuedBy { get; set; }
    public DateTime? IssuedAtUtc { get; set; }
    public string? Notes { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public Order Order { get; set; } = null!;
    public ICollection<CommitmentScheduleBItem> ScheduleBItems { get; set; } = [];
}

// Each line on Schedule B-I (Requirements) or B-II (Exceptions)
public class CommitmentScheduleBItem
{
    public long Id { get; set; }
    public long CommitmentId { get; set; }

    public ScheduleBType Type { get; set; }              // Requirement or Exception
    public int ItemNumber { get; set; }
    public ScheduleBItemStatus Status { get; set; } = ScheduleBItemStatus.Open;
    public string Description { get; set; } = string.Empty;

    // Link back to a finding (optional)
    public long? TitleFindingId { get; set; }

    public string? ResolutionNotes { get; set; }
    public DateTime? ClearedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public TitleCommitment Commitment { get; set; } = null!;
}
