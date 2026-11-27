using OrderIntake.Api.Models;

namespace OrderIntake.Api.Requests;

public record CreateLoanRequest(
    long? LenderPartyId,
    decimal? LoanAmount,
    LoanType? LoanType,
    LienPosition? LienPosition,
    string? LoanNumber);
