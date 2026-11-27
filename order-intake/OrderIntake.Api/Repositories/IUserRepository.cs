using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public interface IUserRepository
{
    Task<List<AppUser>> GetAllActiveAsync();
    Task<AppUser?> GetByPublicIdAsync(Guid publicId);
    Task<bool> UsernameExistsAsync(string username);
    Task<bool> EmailExistsAsync(string email);
    Task AddAsync(AppUser user);
    Task SaveAsync();
}
