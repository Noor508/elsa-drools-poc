namespace OrderIntake.Api.Models;

public class UnderwritingReview
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public UnderwritingStatus Status { get; set; } = UnderwritingStatus.InProgress;

    public string? UnderwriterName { get; set; }
    public string? RiskSummary { get; set; }
    public string? ApprovalNotes { get; set; }
    public bool LiabilityAboveThreshold { get; set; }   // triggers mandatory escalation
    public decimal? LiabilityAmount { get; set; }

    public DateTime? ReviewedAtUtc { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public Order Order { get; set; } = null!;
    public ICollection<UnderwritingRequirement> Requirements { get; set; } = [];
}

// Individual items the underwriter needs cleared before approval
public class UnderwritingRequirement
{
    public long Id { get; set; }
    public long ReviewId { get; set; }

    public UnderwritingRequirementStatus Status { get; set; } = UnderwritingRequirementStatus.Open;
    public string Description { get; set; } = string.Empty;
    public string? AssignedTo { get; set; }
    public string? ResolutionNotes { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime? ClearedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public UnderwritingReview Review { get; set; } = null!;
}
