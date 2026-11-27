using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using MassTransit;
using NCS.Contracts.Messaging;

namespace Elsa.Extensions.NCS.Activities;

/// <summary>
/// NCS Activity: Publish Order Intake Complete
/// Publishes an OrderIntakeComplete message to RabbitMQ via MassTransit.
/// Downstream consumers (email, CRM, notification service) handle it.
///
/// This is the final activity in the NCS Order Intake workflow — it signals
/// that stages 1–3 are complete and the order is ready for Compliance Screening.
///
/// Input:  OrderId     — NCS order integer ID
///         OrderNumber — human-readable order number (e.g. NCS-20261126-1234)
///         PublicId    — short public identifier (12-char)
///         ProductType — from ProductEligibility DMN (e.g. "LendersPolicy")
///         RiskLevel   — from ProductEligibility DMN (Low / Medium / High)
///         CustomerName — customer / company name
///         ContactEmail — primary contact email for notification
/// </summary>
[Activity("NCS", "NCS TitleFlow", "Publishes OrderIntakeComplete to RabbitMQ — triggers email notification and downstream processing.")]
public class PublishOrderIntakeCompleteActivity : CodeActivity
{
    [Input(DisplayName = "Order ID")]
    public Input<string> OrderId { get; set; } = default!;

    [Input(DisplayName = "Order Number")]
    public Input<string> OrderNumber { get; set; } = default!;

    [Input(DisplayName = "Public ID")]
    public Input<string> PublicId { get; set; } = default!;

    [Input(DisplayName = "Product Type", Description = "Output from ProductEligibility DMN.")]
    public Input<string> ProductType { get; set; } = default!;

    [Input(DisplayName = "Risk Level", Description = "Low / Medium / High from ProductEligibility DMN.")]
    public Input<string> RiskLevel { get; set; } = default!;

    [Input(DisplayName = "Customer Name")]
    public Input<string> CustomerName { get; set; } = default!;

    [Input(DisplayName = "Contact Email")]
    public Input<string> ContactEmail { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        var publishEndpoint = context.GetRequiredService<IPublishEndpoint>();

        var message = new OrderIntakeCompleteMessage(
            OrderId: OrderId.Get(context),
            OrderNumber: OrderNumber.Get(context),
            PublicId: PublicId.Get(context),
            ProductType: ProductType.Get(context),
            RiskLevel: RiskLevel.Get(context),
            CustomerName: CustomerName.Get(context),
            ContactEmail: ContactEmail.Get(context),
            CompletedAt: DateTime.UtcNow);

        await publishEndpoint.Publish(message, context.CancellationToken);
    }
}
