using System.Text.Json;
using Elsa.Extensions.NCS.Client;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;

namespace Elsa.Extensions.NCS.Activities;

/// <summary>
/// NCS Activity: Submit Order
/// Finalises the NCS order intake by patching the order with final details.
/// At the workflow level this marks the order as "submitted" (parties + property added).
///
/// Input:  OrderId        — the NCS order integer ID
///         CustomerName   — name of the customer / company
///         ContactEmail   — primary contact email
///         ContactName    — primary contact name
///         ContactPhone   — primary contact phone
///
/// Output: JSON object — updated NCS order summary.
/// </summary>
[Activity("NCS", "NCS TitleFlow", "Finalises and submits the NCS order intake.")]
public class SubmitOrderActivity : CodeActivity<JsonElement>
{
    [Input(DisplayName = "Order ID", Description = "The NCS order PublicId (Guid string) returned by CreateOrderActivity.")]
    public Input<string> OrderId { get; set; } = default!;

    [Input(DisplayName = "Customer Name", Description = "Company or individual customer name.")]
    public Input<string?> CustomerName { get; set; } = default!;

    [Input(DisplayName = "Notes", Description = "Optional closing notes for the order.")]
    public Input<string?> Notes { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        var client = context.GetRequiredService<NcsApiClient>();
        var orderId = OrderId.Get(context);
        var notes = Notes.Get(context);

        var req = new NcsUpdateOrderRequest(Notes: notes ?? "Order intake completed via Elsa workflow.");
        var order = await client.UpdateOrderAsync(orderId, req, context.CancellationToken);

        context.SetResult(JsonSerializer.SerializeToElement(order,
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
    }
}
