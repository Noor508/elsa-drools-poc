using OrderIntake.Api.Models;

namespace OrderIntake.Api.Requests;

public record UpdateOrderRequest(
    string? State,
    string? ZipCode,
    decimal? PurchasePrice,
    DateOnly? EstimatedClosingDate,
    string? Notes);
