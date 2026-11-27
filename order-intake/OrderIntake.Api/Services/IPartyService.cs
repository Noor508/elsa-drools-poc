using OrderIntake.Api.Requests;
using OrderIntake.Api.Responses;

namespace OrderIntake.Api.Services;

public interface IPartyService
{
    Task<List<PartyResponse>> GetAllAsync(string? search);
    Task<PartyResponse> CreateAsync(CreatePartyRequest req);
    Task<PartyResponse> GetByIdAsync(Guid id);
}
