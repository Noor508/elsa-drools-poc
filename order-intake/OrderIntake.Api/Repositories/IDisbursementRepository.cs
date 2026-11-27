using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public interface IDisbursementRepository
{
    Task<List<DisbursementRecord>> GetByOrderAsync(long orderId);
    Task<DisbursementRecord?> GetByIdAsync(long disbursementId, long orderId);
    Task<bool> AllOthersCompleteAsync(long orderId, long excludeId);
    Task AddAsync(DisbursementRecord record);
    Task SaveAsync();
}
