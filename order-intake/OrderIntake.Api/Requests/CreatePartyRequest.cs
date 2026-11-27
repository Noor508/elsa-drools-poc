using OrderIntake.Api.Models;

namespace OrderIntake.Api.Requests;

public record CreatePartyRequest(
    string PartyName,
    PartyType PartyType,
    string? Email,
    string? Phone,
    string? AddressLine1,
    string? City,
    string? State,
    string? ZipCode);
