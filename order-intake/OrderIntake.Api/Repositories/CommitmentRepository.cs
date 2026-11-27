using Microsoft.EntityFrameworkCore;
using OrderIntake.Api.Data;
using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public class CommitmentRepository(AppDbContext db) : ICommitmentRepository
{
    public Task<TitleCommitment?> GetByOrderAsync(long orderId) =>
        db.TitleCommitments.FirstOrDefaultAsync(c => c.OrderId == orderId);

    public Task<TitleCommitment?> GetByOrderWithItemsAsync(long orderId) =>
        db.TitleCommitments.Include(c => c.ScheduleBItems).FirstOrDefaultAsync(c => c.OrderId == orderId);

    public Task<bool> ExistsByOrderAsync(long orderId) =>
        db.TitleCommitments.AnyAsync(c => c.OrderId == orderId);

    public async Task<List<CommitmentScheduleBItem>> GetScheduleBItemsAsync(long orderId, ScheduleBType? type)
    {
        var commitment = await db.TitleCommitments.FirstOrDefaultAsync(c => c.OrderId == orderId);
        if (commitment is null) return [];
        var query = db.CommitmentScheduleBItems.Where(i => i.CommitmentId == commitment.Id);
        if (type.HasValue) query = query.Where(i => i.Type == type.Value);
        return await query.OrderBy(i => i.ItemNumber).ToListAsync();
    }

    public async Task<CommitmentScheduleBItem?> GetScheduleBItemAsync(long itemId, long commitmentId) =>
        await db.CommitmentScheduleBItems.FirstOrDefaultAsync(i => i.Id == itemId && i.CommitmentId == commitmentId);

    public async Task AddAsync(TitleCommitment commitment) => await db.TitleCommitments.AddAsync(commitment);

    public async Task AddScheduleBItemAsync(CommitmentScheduleBItem item) => await db.CommitmentScheduleBItems.AddAsync(item);

    public Task SaveAsync() => db.SaveChangesAsync();
}
