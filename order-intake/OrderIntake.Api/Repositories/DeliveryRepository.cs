using Microsoft.EntityFrameworkCore;
using OrderIntake.Api.Data;
using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public class DeliveryRepository(AppDbContext db) : IDeliveryRepository
{
    public Task<List<DeliveryOrder>> GetByOrderAsync(long orderId) =>
        db.DeliveryOrders.Include(d => d.Items).Where(d => d.OrderId == orderId)
            .OrderByDescending(d => d.CreatedAtUtc).ToListAsync();

    public Task<List<DeliveryOrder>> GetByOrderWithItemsAsync(long orderId) =>
        db.DeliveryOrders.Include(d => d.Items).Where(d => d.OrderId == orderId)
            .OrderByDescending(d => d.CreatedAtUtc).ToListAsync();

    public Task<DeliveryOrder?> GetByIdAsync(long deliveryId, long orderId) =>
        db.DeliveryOrders.FirstOrDefaultAsync(d => d.Id == deliveryId && d.OrderId == orderId);

    public Task<DeliveryOrder?> GetDeliveredByOrderAsync(long orderId) =>
        db.DeliveryOrders.FirstOrDefaultAsync(d => d.OrderId == orderId && d.Status == DeliveryStatus.Delivered);

    public async Task AddAsync(DeliveryOrder delivery) => await db.DeliveryOrders.AddAsync(delivery);

    public Task SaveAsync() => db.SaveChangesAsync();
}
