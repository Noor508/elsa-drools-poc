namespace OrderIntake.Api.Models;

public class OrderLoan
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public long? LenderPartyId { get; set; }
    public int LoanSequence { get; set; } = 1;
    public decimal? LoanAmount { get; set; }
    public LoanType? LoanType { get; set; }
    public LienPosition? LienPosition { get; set; }
    public string? LoanNumber { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public Order Order { get; set; } = null!;
    public Party? LenderParty { get; set; }
}
