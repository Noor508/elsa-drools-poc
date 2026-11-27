using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public interface IOrderRepository
{
    Task<Order?> FindAsync(Guid publicId);
    Task<Order?> FindWithDetailsAsync(Guid publicId);
    Task<Order?> FindWithPartiesAsync(Guid publicId);
    Task<Order?> FindWithLoansAsync(Guid publicId);
    Task<Order?> FindWithPropertiesAsync(Guid publicId);
    Task<List<Order>> ListAsync(string? status, string? search, int page, int pageSize);
    Task<OrderParty?> FindOrderPartyAsync(Guid orderId, long partyId);
    Task<Party?> FindPartyByPublicIdAsync(Guid partyPublicId);
    void AddOrder(Order order);
    void AddProperty(Property property);
    void AddParty(Party party);
    void AdvanceStatus(Order order, OrderStatus next);
    Task<IDisposable> BeginTransactionAsync();
    Task CommitTransactionAsync(IDisposable transaction);
    Task RollbackTransactionAsync(IDisposable transaction);
    Task SaveAsync();
}
