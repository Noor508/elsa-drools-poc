using OrderIntake.Api.Models;

namespace OrderIntake.Api.Responses;

public record OrderSummaryResponse(
    Guid PublicId,
    string OrderNumber,
    string TransactionType,
    string State,
    string? ZipCode,
    decimal? PurchasePrice,
    DateOnly? EstimatedClosingDate,
    string Status,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    string? PropertyCity = null,
    string? PropertyAddress = null);

public record OrderDetailResponse(
    Guid PublicId,
    string OrderNumber,
    string TransactionType,
    string State,
    string? ZipCode,
    decimal? PurchasePrice,
    DateOnly? EstimatedClosingDate,
    string Status,
    string? Notes,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    List<OrderPartyResponse> Parties,
    List<OrderPropertyResponse> Properties,
    List<OrderLoanResponse> Loans,
    List<OrderStatusHistoryResponse> StatusHistory);

public record OrderPartyResponse(
    long Id,
    Guid PartyPublicId,
    string PartyName,
    string PartyType,
    string Role,
    bool IsPrimary,
    string? Email,
    string? Phone);

public record OrderPropertyResponse(
    long Id,
    long PropertyId,
    string? AddressLine1,
    string? City,
    string? State,
    string? ZipCode,
    string? ParcelNumber,
    string? PropertyType,
    bool IsPrimary);

public record OrderLoanResponse(
    long Id,
    int LoanSequence,
    string? LenderName,
    decimal? LoanAmount,
    string? LoanType,
    string? LienPosition,
    string? LoanNumber);

public record OrderStatusHistoryResponse(
    string Status,
    string? FromStatus,
    string? Reason,
    DateTime ChangedAtUtc);

public record PartyResponse(
    Guid PublicId,
    string PartyName,
    string PartyType,
    string? Email,
    string? Phone,
    string? AddressLine1,
    string? City,
    string? State,
    string? ZipCode,
    DateTime CreatedAtUtc);
