using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public interface ISettlementRepository
{
    Task<SettlementStatement?> GetByOrderAsync(long orderId);
    Task AddAsync(SettlementStatement statement);
    Task SaveAsync();
}
