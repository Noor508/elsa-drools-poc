using System.Net.Http.Json;
using System.Text.Json;

namespace Elsa.Extensions.Drools.Engine;

/// <summary>
/// Implements IDecisionEngine by calling the Kogito REST service.
///
/// HOW IT WORKS:
///   1. A workflow reaches the EvaluateDecision activity block.
///   2. The activity calls IDecisionEngine.EvaluateAsync(decisionKey, context).
///   3. This class sends an HTTP POST to Kogito:
///        POST http://localhost:8080/{decisionKey}
///        Body: the JSON context (e.g. { "customerType": "VIP", "orderTotal": 500 })
///   4. Kogito evaluates the matching DMN file and returns the result.
///   5. The result flows back to the workflow.
///
/// KOGITO ENDPOINT FORMAT:
///   Kogito auto-generates one REST endpoint per DMN file in its resources folder.
///   - DiscountTable.dmn  →  POST http://kogito:8080/DiscountTable
///   - greeting.dmn       →  POST http://kogito:8080/greeting
///   No Java code is written — Kogito generates these endpoints automatically.

public class DroolsDecisionEngine(IHttpClientFactory httpClientFactory) : IDecisionEngine
{
    // Named HttpClient configured in DroolsFeature with Kogito base URL.
    private const string HttpClientName = "Kogito";

    public async Task<DecisionResult> EvaluateAsync(string decisionKey, JsonElement context, CancellationToken cancellationToken = default)
    {
        var client = httpClientFactory.CreateClient(HttpClientName);

        // POST /{decisionKey} — Kogito auto-generates one endpoint per DMN file name.
        var response = await client.PostAsJsonAsync(decisionKey, context, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken);
        return new DecisionResult(result);
    }
}
