namespace Elsa.Extensions.Drools.Studio.UIHints;

/// <summary>
/// UI hint constants contributed by the Drools decision activities.
/// The string value must match the UIHint attribute on EvaluateDecision.
/// </summary>
public static class DroolsUIHints
{
    /// <summary>
    /// Renders a dropdown in the workflow designer for picking a Drools/Kogito DMN decision.
    /// The dropdown is populated by calling GET /elsa/api/drools/decisions/.
    /// </summary>
    public const string DecisionPicker = "drools-decision-picker";
}
