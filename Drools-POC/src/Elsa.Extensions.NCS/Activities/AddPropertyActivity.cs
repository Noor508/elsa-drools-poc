using System.Text.Json;
using Elsa.Extensions.NCS.Client;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;

namespace Elsa.Extensions.NCS.Activities;

/// <summary>
/// NCS Activity: Add Property
/// Adds a property parcel to an NCS order.
///
/// Input:  OrderId      — the NCS order integer ID
///         PropertyData — JSON object matching NcsAddPropertyRequest:
///                        { streetAddress, city, state, zipCode, county?, parcelId?,
///                          legalDescription?, propertyType?, acreageOrSqFt? }
///
/// Output: JSON object with the created property record.
/// </summary>
[Activity("NCS", "NCS TitleFlow", "Adds a property to an NCS order.")]
public class AddPropertyActivity : CodeActivity<JsonElement>
{
    [Input(DisplayName = "Order ID", Description = "The NCS order PublicId (Guid string) returned by CreateOrderActivity.")]
    public Input<string> OrderId { get; set; } = default!;

    [Input(DisplayName = "Property Data", Description = "Property object: {addressLine1?, city?, state?, zipCode?, parcelNumber?, propertyType?, legalDescription?}", UIHint = "multiline")]
    public Input<object> PropertyData { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        var client = context.GetRequiredService<NcsApiClient>();
        var orderId = OrderId.Get(context);
        var raw = PropertyData.Get(context);

        if (raw == null)
        {
            context.SetResult(JsonSerializer.SerializeToElement(new { success = false, skipped = true, reason = "No property data in input" }));
            return;
        }

        var json = JsonSerializer.Serialize(raw);
        var req = JsonSerializer.Deserialize<NcsAddPropertyRequest>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Failed to deserialize NCS AddPropertyRequest.");

        await client.AddPropertyAsync(orderId, req, context.CancellationToken);
        context.SetResult(JsonSerializer.SerializeToElement(new { success = true, orderId }));
    }
}
