namespace OrderIntake.Api.Models;

public class Property
{
    public long Id { get; set; }
    public string? AddressLine1 { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? ZipCode { get; set; }
    public string? ParcelNumber { get; set; }
    public PropertyType? PropertyType { get; set; }
    public string? LegalDescription { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<OrderProperty> OrderProperties { get; set; } = [];
}
