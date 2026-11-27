using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderIntake.Api.Models;
using OrderIntake.Api.Services;

namespace OrderIntake.Api.Controllers;

[ApiController]
[Route("api/orders/{orderId:guid}/delivery")]
[Authorize]
[Tags("Stage 17 — Final Delivery")]
public class DeliveryController(IDeliveryService deliveryService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<DeliveryOrderSummary>>> GetDeliveries(Guid orderId) =>
        Ok(await deliveryService.GetDeliveriesAsync(orderId));

    [HttpPost]
    [Authorize(Roles = "Admin,TitleOfficer,Closer,Manager")]
    public async Task<ActionResult<DeliveryOrderSummary>> CreateDelivery(
        Guid orderId, [FromBody] CreateDeliveryRequest req)
    {
        var delivery = await deliveryService.CreateDeliveryAsync(orderId, req);
        return CreatedAtAction(nameof(GetDeliveries), new { orderId }, delivery);
    }

    [HttpPost("{deliveryId:long}/confirm-delivery")]
    [Authorize(Roles = "Admin,TitleOfficer,Closer,Manager")]
    public async Task<IActionResult> ConfirmDelivery(Guid orderId, long deliveryId,
        [FromBody] ConfirmDeliveryRequest req) =>
        Ok(await deliveryService.ConfirmDeliveryAsync(orderId, deliveryId, req));
}

public record CreateDeliveryRequest(
    string RecipientName,
    string RecipientType,
    string? RecipientEmail,
    string? RecipientPhone,
    string? AddressLine1,
    string? City,
    string? State,
    string? ZipCode,
    DeliveryMethod DeliveryMethod,
    string? Carrier,
    string? TrackingNumber,
    string? ServiceLevel,
    string? ElectronicPackageUrl,
    List<string> Documents,
    string? Notes);

public record ConfirmDeliveryRequest(string? ConfirmationReference);

public record DeliveryOrderSummary(
    long Id, string DeliveryOrderNumber, string Status,
    string RecipientName, string RecipientType, string DeliveryMethod,
    string? Carrier, string? TrackingNumber,
    DateTime? ShippedAt, DateTime? DeliveredAt,
    int DocumentCount, DateTime CreatedAt);
