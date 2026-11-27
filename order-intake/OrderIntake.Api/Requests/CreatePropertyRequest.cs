using OrderIntake.Api.Models;

namespace OrderIntake.Api.Requests;

public record CreatePropertyRequest(
    string? AddressLine1,
    string? City,
    string? State,
    string? ZipCode,
    string? ParcelNumber,
    PropertyType? PropertyType,
    string? LegalDescription);
