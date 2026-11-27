namespace OrderIntake.Api.Models;

public class OrderParty
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public long PartyId { get; set; }
    public PartyRole Role { get; set; }
    public bool IsPrimary { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public Order Order { get; set; } = null!;
    public Party Party { get; set; } = null!;
}
