namespace OrderIntake.Api.Models;

public class Order
{
    public long Id { get; set; }
    public Guid PublicId { get; set; } = Guid.NewGuid();
    public string OrderNumber { get; set; } = string.Empty;
    public TransactionType TransactionType { get; set; }
    public string State { get; set; } = string.Empty;
    public string? ZipCode { get; set; }
    public decimal? PurchasePrice { get; set; }
    public DateOnly? EstimatedClosingDate { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Draft;
    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<OrderParty> OrderParties { get; set; } = [];
    public ICollection<OrderProperty> OrderProperties { get; set; } = [];
    public ICollection<OrderLoan> OrderLoans { get; set; } = [];
    public ICollection<OrderStatusHistory> StatusHistory { get; set; } = [];
}
