using Microsoft.EntityFrameworkCore;
using OrderIntake.Api.Data;
using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public class DisbursementRepository(AppDbContext db) : IDisbursementRepository
{
    public Task<List<DisbursementRecord>> GetByOrderAsync(long orderId) =>
        db.DisbursementRecords.Where(d => d.OrderId == orderId).OrderByDescending(d => d.CreatedAtUtc).ToListAsync();

    public Task<DisbursementRecord?> GetByIdAsync(long disbursementId, long orderId) =>
        db.DisbursementRecords.FirstOrDefaultAsync(d => d.Id == disbursementId && d.OrderId == orderId);

    public Task<bool> AllOthersCompleteAsync(long orderId, long excludeId) =>
        db.DisbursementRecords.Where(d => d.OrderId == orderId && d.Id != excludeId)
            .AllAsync(d => d.Status == DisbursementStatus.Completed);

    public async Task AddAsync(DisbursementRecord record) => await db.DisbursementRecords.AddAsync(record);

    public Task SaveAsync() => db.SaveChangesAsync();
}
