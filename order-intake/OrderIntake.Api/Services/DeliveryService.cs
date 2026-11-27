using OrderIntake.Api.Controllers;
using OrderIntake.Api.Middleware;
using OrderIntake.Api.Models;
using OrderIntake.Api.Repositories;

namespace OrderIntake.Api.Services;

public class DeliveryService(IDeliveryRepository deliveryRepo, IPolicyRepository policyRepo, IOrderRepository orderRepo, ILogger<DeliveryService> logger) : IDeliveryService
{
    public async Task<List<DeliveryOrderSummary>> GetDeliveriesAsync(Guid orderId)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");
        var deliveries = await deliveryRepo.GetByOrderWithItemsAsync(order.Id);
        return deliveries.Select(ToSummary).ToList();
    }

    public async Task<DeliveryOrderSummary> CreateDeliveryAsync(Guid orderId, CreateDeliveryRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");

        var policy = await policyRepo.GetIssuedByOrderAsync(order.Id);
        if (policy is null)
            throw new NcsBusinessRuleException("RULE-DEL-GATE",
                "Cannot create delivery: at least one title policy must be issued first");

        var delivery = new DeliveryOrder
        {
            OrderId = order.Id,
            DeliveryOrderNumber = GenerateDeliveryNumber(),
            Status = DeliveryStatus.Pending,
            RecipientName = req.RecipientName,
            RecipientType = req.RecipientType,
            RecipientEmail = req.RecipientEmail,
            RecipientPhone = req.RecipientPhone,
            AddressLine1 = req.AddressLine1,
            City = req.City,
            State = req.State,
            ZipCode = req.ZipCode,
            DeliveryMethod = req.DeliveryMethod,
            Carrier = req.Carrier,
            TrackingNumber = req.TrackingNumber,
            ServiceLevel = req.ServiceLevel,
            ElectronicPackageUrl = req.ElectronicPackageUrl,
            Notes = req.Notes
        };

        foreach (var doc in req.Documents)
            delivery.Items.Add(new DeliveryItem { DocumentType = doc, DocumentName = doc, IsIncluded = true });

        if (req.DeliveryMethod == DeliveryMethod.Email && req.RecipientEmail != null)
        {
            delivery.Status = DeliveryStatus.Shipped;
            delivery.EmailSentAtUtc = DateTime.UtcNow;
            delivery.ShippedAtUtc = DateTime.UtcNow;
        }

        await deliveryRepo.AddAsync(delivery);
        await deliveryRepo.SaveAsync();

        logger.LogInformation("Delivery {Number} created for order {OrderNumber}. Method: {Method}. Recipient: {Recipient}",
            delivery.DeliveryOrderNumber, order.OrderNumber, req.DeliveryMethod, req.RecipientName);

        return ToSummary(delivery);
    }

    public async Task<object> ConfirmDeliveryAsync(Guid orderId, long deliveryId, ConfirmDeliveryRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");
        var delivery = await deliveryRepo.GetByIdAsync(deliveryId, order.Id);
        if (delivery is null) throw new NcsNotFoundException($"Delivery {deliveryId} not found");

        delivery.Status = DeliveryStatus.Delivered;
        delivery.DeliveredAtUtc = DateTime.UtcNow;
        delivery.DeliveryConfirmation = req.ConfirmationReference;
        delivery.UpdatedAtUtc = DateTime.UtcNow;
        orderRepo.AdvanceStatus(order, OrderStatus.DocumentsDelivered);
        await deliveryRepo.SaveAsync();

        logger.LogInformation("Delivery {Number} CONFIRMED for order {OrderNumber}", delivery.DeliveryOrderNumber, order.OrderNumber);
        return new { message = "Delivery confirmed", deliveredAt = delivery.DeliveredAtUtc };
    }

    private static string GenerateDeliveryNumber() =>
        $"DEL-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..6].ToUpper()}";

    private static DeliveryOrderSummary ToSummary(DeliveryOrder d) =>
        new(d.Id, d.DeliveryOrderNumber, d.Status.ToString(),
            d.RecipientName, d.RecipientType, d.DeliveryMethod.ToString(),
            d.Carrier, d.TrackingNumber, d.ShippedAtUtc, d.DeliveredAtUtc,
            d.Items.Count, d.CreatedAtUtc);
}
