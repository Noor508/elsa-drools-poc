using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public interface IPartyRepository
{
    Task<List<Party>> GetAllAsync(string? search);
    Task<Party?> GetByPublicIdAsync(Guid publicId);
    Task AddAsync(Party party);
    Task SaveAsync();
}
