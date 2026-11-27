using Elsa.Workflows.Runtime;
using Elsa.Workflows.Runtime.Filters;
using Elsa.Workflows.Runtime.Options;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace ElsaServer;

/// <summary>
/// Minimal API endpoints for the NCS Order Intake step-resume calls.
///
/// These REPLACE the 4 helper Elsa step workflows (deleted).
/// Rather than triggering new Elsa workflow instances per step, each endpoint calls
/// IWorkflowResumer.ResumeAsync() with a BookmarkFilter (CorrelationId=orderId, Name=eventName).
/// This directly finds and resumes the suspended bookmark — no hash computation, no queue expiry.
///
/// ONE instance per order. All step blocks go green inside that one instance in Studio.
/// </summary>
public static class NcsOrderIntakeEndpoints
{
    public static IEndpointRouteBuilder MapNcsOrderIntakeStepEndpoints(this IEndpointRouteBuilder app)
    {
        // Step 1 — Customer Info
        // Resumes the main workflow at act-wait-step1 (Elsa.Event "NcsStep1CustomerInfo")
        app.MapPost("/api/ncs/order-intake/step1", async (
            [FromBody] JsonElement body,
            [FromServices] IWorkflowResumer workflowResumer,
            CancellationToken ct) =>
        {
            var orderId = GetOrderId(body);
            await ResumeWorkflowStep(workflowResumer, orderId, "NcsStep1CustomerInfo", body, ct);
            return Results.Ok(new
            {
                accepted = true,
                step = 1,
                orderId,
                message = "Step 1 (Customer Info) received. Workflow is processing product eligibility decision."
            });
        }).AllowAnonymous();

        // Step 2 — Parties
        // Resumes at act-wait-step2 (Elsa.Event "NcsStep2Parties")
        app.MapPost("/api/ncs/order-intake/step2", async (
            [FromBody] JsonElement body,
            [FromServices] IWorkflowResumer workflowResumer,
            CancellationToken ct) =>
        {
            var orderId = GetOrderId(body);
            await ResumeWorkflowStep(workflowResumer, orderId, "NcsStep2Parties", body, ct);
            return Results.Ok(new
            {
                accepted = true,
                step = 2,
                orderId,
                message = "Step 2 (Parties) received. Workflow is adding parties to the order."
            });
        }).AllowAnonymous();

        // Step 3a — Property
        // Resumes at act-wait-step3-prop (Elsa.Event "NcsStep3Property")
        app.MapPost("/api/ncs/order-intake/step3-property", async (
            [FromBody] JsonElement body,
            [FromServices] IWorkflowResumer workflowResumer,
            CancellationToken ct) =>
        {
            var orderId = GetOrderId(body);
            await ResumeWorkflowStep(workflowResumer, orderId, "NcsStep3Property", body, ct);
            return Results.Ok(new
            {
                accepted = true,
                step = "3-property",
                orderId,
                message = "Step 3 (Property) received. Workflow is adding property details."
            });
        }).AllowAnonymous();

        // Step 3b — Loan
        // Resumes at act-wait-step3-loan (Elsa.Event "NcsStep3Loan") — final step
        app.MapPost("/api/ncs/order-intake/step3-loan", async (
            [FromBody] JsonElement body,
            [FromServices] IWorkflowResumer workflowResumer,
            CancellationToken ct) =>
        {
            var orderId = GetOrderId(body);
            await ResumeWorkflowStep(workflowResumer, orderId, "NcsStep3Loan", body, ct);
            return Results.Ok(new
            {
                accepted = true,
                step = "3-loan",
                orderId,
                message = "Step 3 (Loan) received. Workflow is finalizing and submitting the order."
            });
        }).AllowAnonymous();

        return app;
    }

    private static async Task ResumeWorkflowStep(
        IWorkflowResumer workflowResumer,
        string? orderId,
        string eventName,
        JsonElement body,
        CancellationToken ct)
    {
        // Filter by CorrelationId only. The Elsa.Event bookmark stores its Name as "Elsa.Event"
        // (the activity type name), not the event name string. Event name is in SerializedPayload.
        // Since this is a sequential workflow, there is exactly 1 active bookmark per order at a time.
        var filter = new BookmarkFilter
        {
            CorrelationId = orderId
        };
        var options = new ResumeBookmarkOptions
        {
            Input = new Dictionary<string, object> { ["Payload"] = body }
        };
        await workflowResumer.ResumeAsync(filter, options, ct);
    }

    private static string? GetOrderId(JsonElement body)
    {
        if (body.TryGetProperty("orderId", out var oid))
            return oid.ToString();
        return null;
    }
}
