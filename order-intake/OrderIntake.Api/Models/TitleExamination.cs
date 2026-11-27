namespace OrderIntake.Api.Models;

public class TitleExamination
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public ExaminationStatus Status { get; set; } = ExaminationStatus.InProgress;
    public string? ExaminerName { get; set; }
    public string? VestingStatement { get; set; }
    public string? ExaminationOpinion { get; set; }
    public string? Notes { get; set; }
    public DateTime? ExaminedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public Order Order { get; set; } = null!;
    public ICollection<TitleFinding> Findings { get; set; } = [];
}

public class TitleFinding
{
    public long Id { get; set; }
    public long ExaminationId { get; set; }
    public FindingType FindingType { get; set; }
    public FindingPriority Priority { get; set; }
    public FindingStatus Status { get; set; } = FindingStatus.Open;
    public string Description { get; set; } = string.Empty;
    public string? HolderName { get; set; }
    public decimal? Amount { get; set; }
    public string? RecordedReference { get; set; }
    public DateOnly? RecordedDate { get; set; }
    public string? ResolutionNotes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public TitleExamination Examination { get; set; } = null!;
}
