using System.Text.Json;
using Elsa.Extensions.NCS.Client;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;

namespace Elsa.Extensions.NCS.Activities;

/// <summary>
/// NCS Activity: Create Order
/// Category "NCS" → appears as "NCS" tab in Elsa Studio.
///
/// Creates a new NCS TitleFlow order and returns the order summary
/// (id, publicId, orderNumber, status) as a JSON object.
///
/// Input:  OrderData — JSON object matching NCS CreateOrderRequest shape:
///           { transactionType, productType?, purchasePrice?, propertyState?,
///             propertyCounty?, anticipatedClosingDate?, customerName?,
///             contactName?, contactEmail?, contactPhone?, notes? }
///
/// Output: { id, publicId, orderNumber, status, transactionType, purchasePrice, createdAt }
/// </summary>
[Activity("NCS", "NCS TitleFlow", "Creates a new order in NCS TitleFlow.")]
public class CreateOrderActivity : CodeActivity<JsonElement>
{
    [Input(DisplayName = "Order Data", Description = "NCS CreateOrderRequest as a JSON object (transactionType, purchasePrice, propertyState, etc.)", UIHint = "multiline")]
    public Input<object> OrderData { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        var client = context.GetRequiredService<NcsApiClient>();
        var raw = OrderData.Get(context);

        // Convert to typed request by going through JSON serialization
        var json = JsonSerializer.Serialize(raw);
        var req = JsonSerializer.Deserialize<NcsCreateOrderRequest>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Failed to deserialize NCS CreateOrderRequest.");

        var order = await client.CreateOrderAsync(req, context.CancellationToken);

        context.SetResult(JsonSerializer.SerializeToElement(order,
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
    }
}
