using System.Text.Json;
using Elsa.Extensions.Drools.Engine;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;

namespace Elsa.Extensions.Drools.Activities;

/// <summary>
/// Elsa workflow activity block: "Evaluate Decision (Drools/Kogito)".
/// Appears in the Studio palette under the "Business Rules" category.
///
/// The workflow designer drags this block into a workflow and configures:
///   - DecisionKey: which DMN decision to evaluate (selected from the dropdown)
///   - Context:     the input data for the decision (e.g. HTTP request body)
///
/// At runtime, this activity calls IDecisionEngine.EvaluateAsync which sends
/// an HTTP POST to the Kogito container and returns the decision result.
/// </summary>
[Activity("Drools", "Business Rules", "Evaluates a Drools/Kogito DMN decision table.")]
public class EvaluateDecision : CodeActivity<JsonElement>
{
    /// <summary>
    /// The DMN decision to evaluate. The UIHint "drools-decision-picker" renders
    /// a dropdown in Studio populated from GET /elsa/api/drools/decisions/.
    /// </summary>
    [Input(DisplayName = "Decision", Description = "The DMN decision table to evaluate. Click the dropdown to select one.", UIHint = "drools-decision-picker")]
    public Input<string> DecisionKey { get; set; } = default!;

    /// <summary>
    /// The runtime data passed as input to the decision engine.
    /// Typically the HTTP request body or a workflow variable.
    /// </summary>
    [Input(DisplayName = "Runtime Data (Context)", Description = "The input data evaluated against the decision table rules (e.g. customerType, orderTotal).", UIHint = "multiline")]
    public Input<object> Context { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        // Resolve the decision engine from DI (registered by DroolsFeature as DroolsDecisionEngine).
        var engine = context.GetRequiredService<IDecisionEngine>();

        var decisionKey = DecisionKey.Get(context);
        var contextValue = Context.Get(context);

        // Serialize the runtime context to JSON for the Kogito REST call.
        var contextJson = JsonSerializer.SerializeToElement(contextValue);

        var result = await engine.EvaluateAsync(decisionKey, contextJson, context.CancellationToken);

        // Set the activity result — accessible by downstream workflow activities.
        context.SetResult(result.Output);
    }
}
