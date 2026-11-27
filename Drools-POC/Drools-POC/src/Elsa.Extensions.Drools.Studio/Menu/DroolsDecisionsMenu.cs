using Elsa.Studio;
using Elsa.Studio.Contracts;
using Elsa.Studio.Models;
using MudBlazor;

namespace Elsa.Extensions.Drools.Studio.Menu;

/// <summary>
/// Adds a "Drools Decisions" entry to the Studio Administration sidebar section.
/// Navigates to the DroolsDecisions.razor page which lists all decision records.
/// </summary>
public class DroolsDecisionsMenu : IMenuProvider
{
    public ValueTask<IEnumerable<MenuItem>> GetMenuItemsAsync(CancellationToken cancellationToken = default)
    {
        var menuItems = new List<MenuItem>
        {
            new()
            {
                Icon = Icons.Material.Filled.Rule,
                Href = "business-rules/drools-decisions",
                Text = "Drools Decisions",
                GroupName = MenuItemGroups.Administration.Name
            }
        };

        return new(menuItems);
    }
}
