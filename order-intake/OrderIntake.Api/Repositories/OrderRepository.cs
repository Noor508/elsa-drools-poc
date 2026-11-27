using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using OrderIntake.Api.Data;
using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public class OrderRepository(AppDbContext db) : IOrderRepository
{
    public Task<Order?> FindAsync(Guid publicId) =>
        db.Orders.FirstOrDefaultAsync(o => o.PublicId == publicId);

    public Task<Order?> FindWithDetailsAsync(Guid publicId) =>
        db.Orders
            .Include(o => o.OrderParties).ThenInclude(op => op.Party)
            .Include(o => o.OrderProperties).ThenInclude(op => op.Property)
            .Include(o => o.OrderLoans).ThenInclude(l => l.LenderParty)
            .Include(o => o.StatusHistory)
            .FirstOrDefaultAsync(o => o.PublicId == publicId);

    public Task<Order?> FindWithPartiesAsync(Guid publicId) =>
        db.Orders.Include(o => o.OrderParties).ThenInclude(op => op.Party)
            .FirstOrDefaultAsync(o => o.PublicId == publicId);

    public Task<Order?> FindWithLoansAsync(Guid publicId) =>
        db.Orders.Include(o => o.OrderLoans).ThenInclude(l => l.LenderParty)
            .FirstOrDefaultAsync(o => o.PublicId == publicId);

    public Task<Order?> FindWithPropertiesAsync(Guid publicId) =>
        db.Orders.Include(o => o.OrderProperties).ThenInclude(op => op.Property)
            .FirstOrDefaultAsync(o => o.PublicId == publicId);

    public async Task<List<Order>> ListAsync(string? status, string? search, int page, int pageSize)
    {
        var query = db.Orders.AsQueryable();
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<OrderStatus>(status, out var parsedStatus))
            query = query.Where(o => o.Status == parsedStatus);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(o => o.OrderNumber.Contains(search) || o.State.Contains(search));
        return await query
            .Include(o => o.OrderProperties).ThenInclude(op => op.Property)
            .OrderByDescending(o => o.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public Task<OrderParty?> FindOrderPartyAsync(Guid orderId, long partyId) =>
        db.OrderParties.Include(x => x.Order)
            .FirstOrDefaultAsync(x => x.Order.PublicId == orderId && x.PartyId == partyId && x.IsActive);

    public Task<Party?> FindPartyByPublicIdAsync(Guid partyPublicId) =>
        db.Parties.FirstOrDefaultAsync(p => p.PublicId == partyPublicId);

    public void AddOrder(Order order) => db.Orders.Add(order);

    public void AddProperty(Property property) => db.Properties.Add(property);

    public void AddParty(Party party) => db.Parties.Add(party);

    public void AdvanceStatus(Order order, OrderStatus next)
    {
        if (order.Status >= next) return;
        var prev = order.Status;
        order.Status = next;
        db.OrderStatusHistory.Add(new OrderStatusHistory { OrderId = order.Id, FromStatus = prev, Status = next });
    }

    public async Task<IDisposable> BeginTransactionAsync() =>
        await db.Database.BeginTransactionAsync();

    public Task CommitTransactionAsync(IDisposable transaction) =>
        ((IDbContextTransaction)transaction).CommitAsync();

    public Task RollbackTransactionAsync(IDisposable transaction) =>
        ((IDbContextTransaction)transaction).RollbackAsync();

    public Task SaveAsync() => db.SaveChangesAsync();
}
