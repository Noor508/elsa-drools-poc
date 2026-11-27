using Elsa.Studio;
using Elsa.Studio.Contracts;
using Elsa.Studio.Models;
using Elsa.Extensions.Drools.Studio.Components;
using Elsa.Extensions.Drools.Studio.UIHints;
using Microsoft.AspNetCore.Components;

namespace Elsa.Extensions.Drools.Studio.Handlers;

/// <summary>
/// Handles the "drools-decision-picker" UI hint for the EvaluateDecision activity.
/// When a workflow designer opens the EvaluateDecision activity block and configures
/// its "Decision" input, this handler renders the DroolsDecisionEditor dropdown component.
/// </summary>
public class DroolsDecisionPickerHandler : IUIHintHandler
{
    public bool GetSupportsUIHint(string uiHint) => uiHint is DroolsUIHints.DecisionPicker;

    public string UISyntax => WellKnownSyntaxNames.Literal;

    public RenderFragment DisplayInputEditor(DisplayInputEditorContext context)
    {
        return builder =>
        {
            builder.OpenComponent(0, typeof(DroolsDecisionEditor));
            builder.AddAttribute(1, nameof(DroolsDecisionEditor.EditorContext), context);
            builder.CloseComponent();
        };
    }
}
