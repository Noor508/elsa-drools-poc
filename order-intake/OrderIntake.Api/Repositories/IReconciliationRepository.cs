using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public interface IReconciliationRepository
{
    Task<FileReconciliation?> GetByOrderAsync(long orderId);
    Task AddAsync(FileReconciliation reconciliation);
    Task SaveAsync();
}
