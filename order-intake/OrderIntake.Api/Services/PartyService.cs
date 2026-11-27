using OrderIntake.Api.Middleware;
using OrderIntake.Api.Models;
using OrderIntake.Api.Repositories;
using OrderIntake.Api.Requests;
using OrderIntake.Api.Responses;

namespace OrderIntake.Api.Services;

public class PartyService(IPartyRepository partyRepo) : IPartyService
{
    public async Task<List<PartyResponse>> GetAllAsync(string? search)
    {
        var parties = await partyRepo.GetAllAsync(search);
        return parties.Select(ToResponse).ToList();
    }

    public async Task<PartyResponse> CreateAsync(CreatePartyRequest req)
    {
        var party = new Party
        {
            PartyName = req.PartyName,
            PartyType = req.PartyType,
            Email = req.Email,
            Phone = req.Phone,
            AddressLine1 = req.AddressLine1,
            City = req.City,
            State = req.State,
            ZipCode = req.ZipCode
        };
        await partyRepo.AddAsync(party);
        await partyRepo.SaveAsync();
        return ToResponse(party);
    }

    public async Task<PartyResponse> GetByIdAsync(Guid id)
    {
        var party = await partyRepo.GetByPublicIdAsync(id);
        if (party is null) throw new NcsNotFoundException($"Party {id} not found");
        return ToResponse(party);
    }

    private static PartyResponse ToResponse(Party p) => new(
        p.PublicId, p.PartyName, p.PartyType.ToString(),
        p.Email, p.Phone, p.AddressLine1, p.City, p.State, p.ZipCode, p.CreatedAtUtc);
}
