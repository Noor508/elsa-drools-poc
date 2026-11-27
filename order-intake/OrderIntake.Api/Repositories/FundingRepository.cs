using Microsoft.EntityFrameworkCore;
using OrderIntake.Api.Data;
using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public class FundingRepository(AppDbContext db) : IFundingRepository
{
    public Task<List<FundingRecord>> GetByOrderAsync(long orderId) =>
        db.FundingRecords.Where(f => f.OrderId == orderId).OrderByDescending(f => f.CreatedAtUtc).ToListAsync();

    public Task<FundingRecord?> GetByIdAsync(long fundingId, long orderId) =>
        db.FundingRecords.FirstOrDefaultAsync(f => f.Id == fundingId && f.OrderId == orderId);

    public Task<FundingRecord?> GetConfirmedByOrderAsync(long orderId) =>
        db.FundingRecords.FirstOrDefaultAsync(f => f.OrderId == orderId && f.GoodFundsConfirmed);

    public async Task AddAsync(FundingRecord record) => await db.FundingRecords.AddAsync(record);

    public Task SaveAsync() => db.SaveChangesAsync();
}
