using OrderIntake.Api.Models;

namespace OrderIntake.Api.Requests;

public record AddOrderPartyRequest(
    Guid PartyPublicId,
    PartyRole Role,
    bool IsPrimary = false);
