using System.Text.Json;

namespace Elsa.Extensions.Drools.Engine;

/// <summary>
/// Abstraction over the Drools/Kogito decision engine.
/// The workflow activity (EvaluateDecision) calls this interface.
/// The concrete implementation (DroolsDecisionEngine) sends the request
/// to the Kogito REST service over HTTP.
/// </summary>
public interface IDecisionEngine
{
    /// <param name="decisionKey">
    /// The name of the DMN decision to evaluate (matches the DMN file name without extension,
    /// e.g. "DiscountTable" or "greeting"). Kogito exposes one endpoint per DMN file.
    /// </param>
    /// <param name="context">Input data to evaluate the decision against (e.g. customerType, orderTotal).</param>
    /// <param name="cancellationToken">Propagated from the Elsa activity execution context.</param>
    Task<DecisionResult> EvaluateAsync(string decisionKey, JsonElement context, CancellationToken cancellationToken = default);
}

/// <summary>
/// The structured result returned by the Kogito REST endpoint after evaluating a DMN decision.
/// </summary>
/// <param name="Output">The decision output (e.g. { discountPercent: 20, freeShipping: true }).</param>
public record DecisionResult(JsonElement Output);
