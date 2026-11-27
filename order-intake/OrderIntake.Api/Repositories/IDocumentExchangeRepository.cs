using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public interface IDocumentExchangeRepository
{
    Task<List<DocumentPackage>> GetByOrderAsync(long orderId);
    Task<DocumentPackage?> GetByIdAsync(long packageId, long orderId);
    Task AddAsync(DocumentPackage package);
    Task SaveAsync();
}
