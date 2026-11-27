namespace OrderIntake.Api.Models;

public class OrderStatusHistory
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public OrderStatus Status { get; set; }
    public OrderStatus? FromStatus { get; set; }
    public string? Reason { get; set; }
    public long ChangedByUserId { get; set; } = 1;
    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
}
