using OrderIntake.Api.Controllers;

namespace OrderIntake.Api.Services;

public interface IDeliveryService
{
    Task<List<DeliveryOrderSummary>> GetDeliveriesAsync(Guid orderId);
    Task<DeliveryOrderSummary> CreateDeliveryAsync(Guid orderId, CreateDeliveryRequest req);
    Task<object> ConfirmDeliveryAsync(Guid orderId, long deliveryId, ConfirmDeliveryRequest req);
}
