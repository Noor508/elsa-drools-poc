using System.Text.Json;
using Elsa.Extensions.NCS.Client;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;

namespace Elsa.Extensions.NCS.Activities;

/// <summary>
/// NCS Activity: Add Parties
/// Adds one or more parties (Buyer, Seller, Lender, etc.) to an NCS order.
///
/// Input:  OrderId  — the NCS order integer ID
///         Parties  — JSON array of party objects, each matching NcsAddPartyRequest:
///                    { partyName, role, email?, phone?, taxId?, entityType?, isPrimary, address? }
///
/// Output: JSON array of created party responses.
/// </summary>
[Activity("NCS", "NCS TitleFlow", "Adds parties (Buyer, Seller, Lender, etc.) to an NCS order.")]
public class AddPartiesActivity : CodeActivity<JsonElement>
{
    [Input(DisplayName = "Order ID", Description = "The NCS order PublicId (Guid string) returned by CreateOrderActivity. Access via: order.publicId")]
    public Input<string> OrderId { get; set; } = default!;

    [Input(DisplayName = "Parties", Description = "Array of party objects: [{partyName, role, partyType?, email?, phone?, isPrimary?, addressLine1?, city?, state?, zipCode?}]", UIHint = "multiline")]
    public Input<object> Parties { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        var client = context.GetRequiredService<NcsApiClient>();
        var orderId = OrderId.Get(context);
        var partiesRaw = Parties.Get(context);

        var json = JsonSerializer.Serialize(partiesRaw);
        var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var requests = JsonSerializer.Deserialize<List<NcsAddPartyInput>>(json, opts)
            ?? throw new InvalidOperationException("Failed to deserialize party list.");

        var results = new List<NcsPartyResponse>();
        foreach (var req in requests)
        {
            var party = await client.AddPartyAsync(orderId, req, context.CancellationToken);
            results.Add(party);
        }

        context.SetResult(JsonSerializer.SerializeToElement(results,
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
    }
}
