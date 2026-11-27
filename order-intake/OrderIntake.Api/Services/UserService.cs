using OrderIntake.Api.Controllers;
using OrderIntake.Api.Middleware;
using OrderIntake.Api.Models;
using OrderIntake.Api.Repositories;

namespace OrderIntake.Api.Services;

public class UserService(IUserRepository userRepo, ILogger<UserService> logger) : IUserService
{
    public async Task<List<UserSummary>> GetAllAsync()
    {
        var users = await userRepo.GetAllActiveAsync();
        return users.Select(ToSummary).ToList();
    }

    public async Task<UserSummary> GetByIdAsync(Guid id)
    {
        var user = await userRepo.GetByPublicIdAsync(id);
        if (user is null) throw new NcsNotFoundException($"User {id} not found");
        return ToSummary(user);
    }

    public async Task<UserSummary> CreateAsync(CreateUserRequest req)
    {
        if (await userRepo.UsernameExistsAsync(req.Username))
            throw new NcsValidationException($"Username '{req.Username}' is already taken");
        if (await userRepo.EmailExistsAsync(req.Email))
            throw new NcsValidationException($"Email '{req.Email}' is already registered");

        var user = new AppUser
        {
            Username = req.Username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
            FirstName = req.FirstName,
            LastName = req.LastName,
            Email = req.Email,
            Phone = req.Phone,
            Roles = string.Join(",", req.Roles),
            BranchCode = req.BranchCode,
            IsActive = true
        };
        await userRepo.AddAsync(user);
        await userRepo.SaveAsync();
        logger.LogInformation("User {Username} created with roles: {Roles}", user.Username, user.Roles);
        return ToSummary(user);
    }

    public async Task<UserSummary> UpdateAsync(Guid id, UpdateUserRequest req)
    {
        var user = await userRepo.GetByPublicIdAsync(id);
        if (user is null) throw new NcsNotFoundException($"User {id} not found");
        if (req.FirstName is not null) user.FirstName = req.FirstName;
        if (req.LastName is not null) user.LastName = req.LastName;
        if (req.Phone is not null) user.Phone = req.Phone;
        if (req.Roles is not null) user.Roles = string.Join(",", req.Roles);
        if (req.BranchCode is not null) user.BranchCode = req.BranchCode;
        user.UpdatedAtUtc = DateTime.UtcNow;
        await userRepo.SaveAsync();
        return ToSummary(user);
    }

    public async Task DeactivateAsync(Guid id)
    {
        var user = await userRepo.GetByPublicIdAsync(id);
        if (user is null) throw new NcsNotFoundException($"User {id} not found");
        user.IsActive = false;
        user.UpdatedAtUtc = DateTime.UtcNow;
        await userRepo.SaveAsync();
        logger.LogInformation("User {Username} deactivated", user.Username);
    }

    private static UserSummary ToSummary(AppUser u) =>
        new(u.PublicId, u.Username, u.FirstName, u.LastName, u.Email,
            u.Roles.Split(',').Select(r => r.Trim()).ToArray(),
            u.BranchCode, u.IsActive, u.LastLoginAtUtc, u.CreatedAtUtc);
}
