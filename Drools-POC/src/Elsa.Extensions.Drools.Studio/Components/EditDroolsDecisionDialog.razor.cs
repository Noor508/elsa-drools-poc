using Elsa.Extensions.Drools.Studio.Services;
using Elsa.Studio.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;

namespace Elsa.Extensions.Drools.Studio.Components;

public partial class EditDroolsDecisionDialog : IAsyncDisposable
{
    private string _key = "";
    private string _name = "";
    private string? _description;
    private string _content = "";
    private string? _saveComment;
    private bool _saving;

    private bool _editorLoading = true;
    private bool _editorError;
    private readonly string _editorContainerId = $"dmn-canvas-{Guid.NewGuid():N}";

    private bool _versionsLoading;
    private ICollection<DroolsDecisionVersionSummary> _versions = [];
    private DroolsDecisionVersionSummary? _previewVersion;

    private bool _jsLoaded;

    [Parameter] public bool IsNew { get; set; } = true;
    [Parameter] public string Key { get; set; } = "";
    [Parameter] public string Name { get; set; } = "";
    [Parameter] public string? Description { get; set; }
    [Parameter] public string Content { get; set; } = "";

    [Inject] private IBackendApiClientProvider ApiClientProvider { get; set; } = null!;
    [Inject] private ISnackbar Snackbar { get; set; } = null!;
    [Inject] private IJSRuntime JS { get; set; } = null!;

    [CascadingParameter] private IMudDialogInstance MudDialog { get; set; } = default!;

    private const string DefaultDmnTemplate = """
        <?xml version="1.0" encoding="UTF-8"?>
        <definitions xmlns="https://www.omg.org/spec/DMN/20191111/MODEL/"
                     xmlns:dmndi="https://www.omg.org/spec/DMN/20191111/DMNDI/"
                     xmlns:dc="http://www.omg.org/spec/DMN/20180521/DC/"
                     id="Definitions_1"
                     name="Definitions"
                     namespace="http://camunda.org/schema/1.0/dmn">
          <decision id="Decision_1" name="Decision">
            <decisionTable id="decisionTable_1" hitPolicy="UNIQUE">
              <input id="input_1" label="Input">
                <inputExpression id="inputExpression_1" typeRef="string">
                  <text></text>
                </inputExpression>
              </input>
              <output id="output_1" label="Output" typeRef="string" />
              <rule id="rule_1">
                <inputEntry id="inputEntry_1"><text></text></inputEntry>
                <outputEntry id="outputEntry_1"><text></text></outputEntry>
              </rule>
            </decisionTable>
          </decision>
        </definitions>
        """;

    protected override void OnInitialized()
    {
        _key = Key;
        _name = Name;
        _description = Description;
        _content = string.IsNullOrWhiteSpace(Content) ? DefaultDmnTemplate : Content;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender || _jsLoaded) return;
        _jsLoaded = true;

        try
        {
            // Scripts are loaded statically in index.html — call init directly.
            var ok = await JS.InvokeAsync<bool>("DmnEditor.init", _editorContainerId, _content);
            _editorError = !ok;
        }
        catch (Exception ex)
        {
            _editorError = true;
            Console.Error.WriteLine($"[DmnEditor] JS init failed: {ex.Message}");
        }
        finally
        {
            _editorLoading = false;
            StateHasChanged();
        }

        if (!IsNew)
            await LoadVersionsAsync();
    }

    private async Task LoadVersionsAsync()
    {
        _versionsLoading = true;
        try
        {
            var api = await ApiClientProvider.GetApiAsync<IDroolsDecisionsApi>();
            _versions = await api.ListVersionsAsync(_key);
        }
        catch { /* non-critical */ }
        finally
        {
            _versionsLoading = false;
            StateHasChanged();
        }
    }

    private async Task PreviewVersionAsync(DroolsDecisionVersionSummary v)
    {
        _previewVersion = v;
        try
        {
            var api = await ApiClientProvider.GetApiAsync<IDroolsDecisionsApi>();
            var record = await api.GetVersionAsync(_key, v.Version);
            if (!_editorError)
                await JS.InvokeAsync<bool>("DmnEditor.init", _editorContainerId, record.Content);
            else
                _content = record.Content;
        }
        catch (Exception e)
        {
            Snackbar.Add($"Could not load v{v.Version}: {e.Message}", Severity.Error);
        }
        StateHasChanged();
    }

    private async Task RollbackAsync()
    {
        if (_previewVersion is null) return;
        _saving = true;
        try
        {
            var api = await ApiClientProvider.GetApiAsync<IDroolsDecisionsApi>();
            var saved = await api.RollbackAsync(_key, _previewVersion.Version);
            Snackbar.Add($"Rolled back to v{_previewVersion.Version}. Rules updated.", Severity.Success);
            MudDialog.Close(DialogResult.Ok(saved));
        }
        catch (Exception e)
        {
            Snackbar.Add(e.Message, Severity.Error);
        }
        finally
        {
            _saving = false;
        }
    }

    private void ClearPreview() => _previewVersion = null;

    private void Cancel() => MudDialog.Cancel();

    private async Task SubmitAsync()
    {
        // Get latest XML from dmn-js editor (unless in error/fallback mode).
        if (!_editorError)
        {
            var xml = await JS.InvokeAsync<string?>("DmnEditor.getXml");
            if (!string.IsNullOrWhiteSpace(xml))
                _content = xml;
        }

        if (string.IsNullOrWhiteSpace(_content))
        {
            Snackbar.Add("DMN content is required.", Severity.Warning);
            return;
        }

        _saving = true;
        try
        {
            var api = await ApiClientProvider.GetApiAsync<IDroolsDecisionsApi>();
            var request = new SaveDroolsDecisionRequest(_key, _name, _description, _content, _saveComment);
            var saved = IsNew
                ? await api.CreateAsync(request)
                : await api.UpdateAsync(_key, request);

            MudDialog.Close(DialogResult.Ok(saved));
        }
        catch (Exception e)
        {
            Snackbar.Add(e.Message, Severity.Error);
        }
        finally
        {
            _saving = false;
        }
    }

    public async ValueTask DisposeAsync()
    {
        try { await JS.InvokeVoidAsync("DmnEditor.destroy"); } catch { }
    }
}
