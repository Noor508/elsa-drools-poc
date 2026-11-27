using OrderIntake.Api.Controllers;

namespace OrderIntake.Api.Services;

public interface IUserService
{
    Task<List<UserSummary>> GetAllAsync();
    Task<UserSummary> GetByIdAsync(Guid id);
    Task<UserSummary> CreateAsync(CreateUserRequest req);
    Task<UserSummary> UpdateAsync(Guid id, UpdateUserRequest req);
    Task DeactivateAsync(Guid id);
}
