using System.Text.Json;
using Elsa.Extensions.NCS.Client;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;

namespace Elsa.Extensions.NCS.Activities;

/// <summary>
/// NCS Activity: Add Loan
/// Adds a loan to an NCS order (required for purchase transactions with financing).
///
/// Input:  OrderId  — the NCS order integer ID
///         LoanData — JSON object matching NcsAddLoanRequest:
///                    { lenderName, loanAmount, loanType, productType, notes? }
///
/// Output: JSON object with the created loan record.
/// </summary>
[Activity("NCS", "NCS TitleFlow", "Adds a loan to an NCS order.")]
public class AddLoanActivity : CodeActivity<JsonElement>
{
    [Input(DisplayName = "Order ID", Description = "The NCS order PublicId (Guid string) returned by CreateOrderActivity.")]
    public Input<string> OrderId { get; set; } = default!;

    [Input(DisplayName = "Loan Data", Description = "Loan object: {loanAmount?, loanType?, lienPosition?, loanNumber?} — LoanType: Conventional/FHA/VA/Commercial/Bridge/Construction; LienPosition: First/Second/Third", UIHint = "multiline")]
    public Input<object> LoanData { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        var client = context.GetRequiredService<NcsApiClient>();
        var orderId = OrderId.Get(context);
        var raw = LoanData.Get(context);

        if (raw == null)
        {
            context.SetResult(JsonSerializer.SerializeToElement(new { success = false, skipped = true, reason = "No loan data in input" }));
            return;
        }

        var json = JsonSerializer.Serialize(raw);
        var req = JsonSerializer.Deserialize<NcsAddLoanRequest>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Failed to deserialize NCS AddLoanRequest.");

        await client.AddLoanAsync(orderId, req, context.CancellationToken);
        context.SetResult(JsonSerializer.SerializeToElement(new { success = true, orderId }));
    }
}
