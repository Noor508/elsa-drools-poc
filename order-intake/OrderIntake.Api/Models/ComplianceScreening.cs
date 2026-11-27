namespace OrderIntake.Api.Models;

public class ComplianceScreening
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public long PartyId { get; set; }
    public ScreeningType ScreeningType { get; set; }
    public ScreeningStatus Status { get; set; } = ScreeningStatus.Pending;
    public string? ResultDetail { get; set; }
    public string? ScreenedBySystem { get; set; }
    public string? ReviewNotes { get; set; }
    public string? ReviewedBy { get; set; }
    public DateTime? ScreenedAtUtc { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public Order Order { get; set; } = null!;
    public Party Party { get; set; } = null!;
}
