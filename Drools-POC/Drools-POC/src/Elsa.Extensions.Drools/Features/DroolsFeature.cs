using Elsa.Common;
using Elsa.Extensions.Drools.Activities;
using Elsa.Extensions.Drools.Engine;
using Elsa.Extensions.Drools.Persistence;
using Elsa.Extensions.Drools.Persistence.EFCore;
using Elsa.Extensions;
using Elsa.Features;
using Elsa.Features.Abstractions;
using Elsa.Features.Services;
using Elsa.Persistence.EFCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Elsa.Extensions.Drools.Features;

/// <summary>
/// Elsa feature that wires up the entire Drools/Kogito extension into the DI container.
///
/// WHAT THIS REGISTERS:
///   1. EvaluateDecision activity — appears in Studio palette under "Business Rules".
///   2. DroolsDecisionEngine — the IDecisionEngine implementation that calls Kogito via HTTP.
///   3. Named HttpClient "Kogito" — preconfigured with the Kogito base URL (from "Kogito:BaseUrl" config).
///   4. IDecisionStore (EfCoreDecisionStore) — SQLite-backed store for Studio admin panel.
///   5. EF Core migration startup task — creates the Decisions table on first run.
///
/// CONFIGURATION:
///   In appsettings.json:
///     "Kogito": { "BaseUrl": "http://localhost:8080" }
///
/// USAGE IN Program.cs:
///   elsa.UseDroolsDecisions(drools => drools.UseEntityFrameworkCoreStore(...));
/// </summary>
public class DroolsFeature(IModule module) : FeatureBase(module)
{
    private Action<IServiceCollection> _configureStore = _ => { };
    private Action<IServiceCollection> _configureHostedServices = _ => { };

    public DroolsFeature UseEntityFrameworkCoreStore(Action<DbContextOptionsBuilder> configureDbContext)
    {
        _configureStore = services =>
        {
            services.AddDbContextFactory<DroolsDecisionsDbContext>(configureDbContext);
            services.AddSingleton<IDecisionStore, EfCoreDecisionStore>();
            services.Configure<MigrationOptions>(o => o.RunMigrations[typeof(DroolsDecisionsDbContext)] = true);
        };
        _configureHostedServices = services =>
            services.AddStartupTask<RunMigrationsStartupTask<DroolsDecisionsDbContext>>();
        return this;
    }

    // Step 1: Register the EvaluateDecision activity block so it appears in Studio.
    public override void Configure()
    {
        Module.AddActivitiesFrom<DroolsFeature>();
    }

    // Step 2: Register schema migration startup task.
    public override void ConfigureHostedServices()
    {
        _configureHostedServices(Services);
    }

    // Step 3: Register the decision store, the HTTP client for Kogito, and the engine.
    public override void Apply()
    {
        _configureStore(Services);

        // Register a named HttpClient pointing at the Kogito container.
        // BaseUrl is read from "Kogito:BaseUrl" in appsettings.json.
        Services.AddHttpClient("Kogito", (sp, client) =>
        {
            var config = sp.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>();
            var baseUrl = config["Kogito:BaseUrl"] ?? "http://localhost:8080";
            client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
        });

        // DroolsDecisionEngine calls the "Kogito" named HttpClient to evaluate DMN decisions.
        Services.AddSingleton<IDecisionEngine, DroolsDecisionEngine>();
    }
}

public static class DroolsFeatureExtensions
{
    public static IModule UseDroolsDecisions(this IModule module, Action<DroolsFeature>? configure = null)
    {
        module.Configure(configure);
        return module;
    }
}
