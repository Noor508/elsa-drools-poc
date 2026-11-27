using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public interface IPricingRepository
{
    Task<List<PricingQuote>> GetByOrderAsync(long orderId);
    Task<PricingQuote?> GetByIdAsync(long quoteId, long orderId);
    Task AddAsync(PricingQuote quote);
    Task SaveAsync();
}
