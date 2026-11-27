using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public interface IDeliveryRepository
{
    Task<List<DeliveryOrder>> GetByOrderAsync(long orderId);
    Task<DeliveryOrder?> GetByIdAsync(long deliveryId, long orderId);
    Task<DeliveryOrder?> GetDeliveredByOrderAsync(long orderId);
    Task<List<DeliveryOrder>> GetByOrderWithItemsAsync(long orderId);
    Task AddAsync(DeliveryOrder delivery);
    Task SaveAsync();
}
