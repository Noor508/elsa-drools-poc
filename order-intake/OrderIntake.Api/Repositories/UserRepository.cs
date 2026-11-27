using Microsoft.EntityFrameworkCore;
using OrderIntake.Api.Data;
using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public class UserRepository(AppDbContext db) : IUserRepository
{
    public Task<List<AppUser>> GetAllActiveAsync() =>
        db.AppUsers.Where(u => u.IsActive).OrderBy(u => u.LastName).ToListAsync();

    public Task<AppUser?> GetByPublicIdAsync(Guid publicId) =>
        db.AppUsers.FirstOrDefaultAsync(u => u.PublicId == publicId);

    public Task<bool> UsernameExistsAsync(string username) =>
        db.AppUsers.AnyAsync(u => u.Username == username);

    public Task<bool> EmailExistsAsync(string email) =>
        db.AppUsers.AnyAsync(u => u.Email == email);

    public async Task AddAsync(AppUser user) => await db.AppUsers.AddAsync(user);

    public Task SaveAsync() => db.SaveChangesAsync();
}
