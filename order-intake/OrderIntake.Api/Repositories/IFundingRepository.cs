using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public interface IFundingRepository
{
    Task<List<FundingRecord>> GetByOrderAsync(long orderId);
    Task<FundingRecord?> GetByIdAsync(long fundingId, long orderId);
    Task<FundingRecord?> GetConfirmedByOrderAsync(long orderId);
    Task AddAsync(FundingRecord record);
    Task SaveAsync();
}
