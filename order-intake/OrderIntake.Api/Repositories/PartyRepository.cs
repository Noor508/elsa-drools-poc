using Microsoft.EntityFrameworkCore;
using OrderIntake.Api.Data;
using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public class PartyRepository(AppDbContext db) : IPartyRepository
{
    public async Task<List<Party>> GetAllAsync(string? search)
    {
        var query = db.Parties.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.PartyName.Contains(search) || (p.Email != null && p.Email.Contains(search)));
        return await query.OrderBy(p => p.PartyName).Take(100).ToListAsync();
    }

    public Task<Party?> GetByPublicIdAsync(Guid publicId) =>
        db.Parties.FirstOrDefaultAsync(p => p.PublicId == publicId);

    public async Task AddAsync(Party party) => await db.Parties.AddAsync(party);

    public Task SaveAsync() => db.SaveChangesAsync();
}
