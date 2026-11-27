using Microsoft.EntityFrameworkCore;
using OrderIntake.Api.Data;
using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public class PricingRepository(AppDbContext db) : IPricingRepository
{
    public Task<List<PricingQuote>> GetByOrderAsync(long orderId) =>
        db.PricingQuotes.Include(q => q.FeeItems).Where(q => q.OrderId == orderId)
            .OrderByDescending(q => q.CreatedAtUtc).ToListAsync();

    public Task<PricingQuote?> GetByIdAsync(long quoteId, long orderId) =>
        db.PricingQuotes.Include(q => q.FeeItems).FirstOrDefaultAsync(q => q.Id == quoteId && q.OrderId == orderId);

    public async Task AddAsync(PricingQuote quote) => await db.PricingQuotes.AddAsync(quote);

    public Task SaveAsync() => db.SaveChangesAsync();
}
