using OrderIntake.Api.Models;

namespace OrderIntake.Api.Requests;

public record CreateOrderRequest(
    TransactionType TransactionType,
    string State,
    string? ZipCode,
    decimal? PurchasePrice,
    DateOnly? EstimatedClosingDate,
    string? Notes);
