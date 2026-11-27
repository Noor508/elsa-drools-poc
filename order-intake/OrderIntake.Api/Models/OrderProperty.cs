namespace OrderIntake.Api.Models;

public class OrderProperty
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public long PropertyId { get; set; }
    public bool IsPrimary { get; set; } = true;
    public int SequenceNo { get; set; } = 1;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public Order Order { get; set; } = null!;
    public Property Property { get; set; } = null!;
}
