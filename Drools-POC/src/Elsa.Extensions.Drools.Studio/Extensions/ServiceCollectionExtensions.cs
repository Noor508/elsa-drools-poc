using Elsa.Extensions.Drools.Studio.Handlers;
using Elsa.Extensions.Drools.Studio.Menu;
using Elsa.Extensions.Drools.Studio.Services;
using Elsa.Studio.Contracts;
using Elsa.Studio.Extensions;
using Elsa.Studio.Models;
using Microsoft.Extensions.DependencyInjection;

namespace Elsa.Extensions.Drools.Studio.Extensions;

/// <summary>
/// Registers the Drools decisions Studio module:
///   - The "Drools Decisions" sidebar menu item
///   - The "drools-decision-picker" UI hint handler (renders dropdown in workflow designer)
///   - The IDroolsDecisionsApi Refit client (calls /elsa/api/drools/decisions endpoints)
/// </summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDroolsDecisionsModule(this IServiceCollection services, BackendApiConfig backendApiConfig)
    {
        return services
            .AddScoped<IFeature, Feature>()
            .AddScoped<IMenuProvider, DroolsDecisionsMenu>()
            .AddUIHintHandler<DroolsDecisionPickerHandler>()
            .AddRemoteApi<IDroolsDecisionsApi>(backendApiConfig);
    }
}
