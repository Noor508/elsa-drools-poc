using Elsa.Extensions.Drools.Studio.Services;
using Elsa.Studio.Contracts;
using Elsa.Studio.Models;
using Microsoft.AspNetCore.Components;
using Refit;

namespace Elsa.Extensions.Drools.Studio.Components;

/// <summary>
/// Renders a decision-table dropdown in the workflow activity panel when a user
/// configures the "Decision" input of an EvaluateDecision activity block.
/// Loads available decisions from GET /elsa/api/drools/decisions.
/// </summary>
public partial class DroolsDecisionEditor
{
    private bool _loading = true;
    private bool _loadError;
    private ICollection<DroolsDecisionSummary> _decisions = [];
    private string? _selectedKey;

    [Parameter] public DisplayInputEditorContext EditorContext { get; set; } = null!;

    [Inject] private IBackendApiClientProvider BackendApiClientProvider { get; set; } = null!;

    protected override async Task OnInitializedAsync()
    {
        _selectedKey = EditorContext.GetLiteralValueOrDefault();

        try
        {
            var api = await BackendApiClientProvider.GetApiAsync<IDroolsDecisionsApi>(CancellationToken.None);
            _decisions = await api.ListAsync(CancellationToken.None);
            _loadError = false;
        }
        catch
        {
            _loadError = true;
        }
        finally
        {
            _loading = false;
        }
    }

    private async Task OnDecisionSelected(string key)
    {
        _selectedKey = key;
        await EditorContext.UpdateValueOrLiteralExpressionAsync(key);
    }
}
