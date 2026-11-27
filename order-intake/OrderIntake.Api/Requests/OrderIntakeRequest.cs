using OrderIntake.Api.Models;

namespace OrderIntake.Api.Requests;

public record OrderIntakeRequest(
    OrderIntakeOrderData Order,
    OrderIntakePropertyData? Property = null,
    OrderIntakePartyData? Party = null,
    OrderIntakeLoanData? Loan = null
);

public record OrderIntakeOrderData(
    TransactionType TransactionType,
    string State,
    string? ZipCode = null,
    decimal? PurchasePrice = null,
    DateOnly? EstimatedClosingDate = null,
    string? Notes = null
);

public record OrderIntakePropertyData(
    string? AddressLine1 = null,
    string? City = null,
    string? State = null,
    string? ZipCode = null,
    PropertyType? PropertyType = null,
    string? ParcelNumber = null,
    string? LegalDescription = null
);

public record OrderIntakePartyData(
    string PartyName,
    PartyType PartyType = PartyType.Individual,
    PartyRole Role = PartyRole.Buyer,
    string? Email = null,
    string? Phone = null
);

public record OrderIntakeLoanData(
    decimal? LoanAmount = null,
    LoanType? LoanType = null,
    LienPosition? LienPosition = null,
    string? LenderName = null
);
