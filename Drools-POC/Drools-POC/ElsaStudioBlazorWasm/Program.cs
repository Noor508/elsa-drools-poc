/*
 * Program.cs — ElsaStudioBlazorWasm (Drools POC)
 *
 * Entry point for the Blazor WebAssembly Studio frontend.
 * This file is IDENTICAL to the GoRules POC version except:
 *   - Imports Elsa.Extensions.Drools.Studio.Extensions (not Zen.Studio)
 *   - Calls AddDroolsDecisionsModule() (not AddZenDecisionsModule())
 *
 * The Studio connects to ElsaServer on port 5002 (configured in wwwroot/appsettings.json).
 * GoRules POC Studio runs on port 6001 — this Drools POC Studio uses port 6002.
 */

using Elsa.Studio.Authentication.Abstractions.Models;
using Elsa.Studio.Authentication.UI.Extensions;
using Elsa.Studio.Authentication.ElsaIdentity.BlazorWasm.Extensions;
using Elsa.Studio.Authentication.ElsaIdentity.HttpMessageHandlers;
using Elsa.Studio.Authentication.ElsaIdentity.UI.Extensions;
using Elsa.Studio.Authentication.OpenIdConnect.BlazorWasm.Extensions;
using Elsa.Studio.Authentication.OpenIdConnect.HttpMessageHandlers;
using Elsa.Studio.Contracts;
using Elsa.Studio.Core.BlazorWasm.Extensions;
using Elsa.Studio.Dashboard.Extensions;
using Elsa.Studio.Extensions;
using Elsa.Studio.Localization.BlazorWasm.Extensions;
using Elsa.Studio.Localization.Models;
using Elsa.Studio.Models;
using Elsa.Studio.Shell;
using Elsa.Studio.Shell.Extensions;
using Elsa.Studio.Workflows.Designer.Extensions;
using Elsa.Studio.Workflows.Extensions;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

// KEY CHANGE: import the Drools Studio module (replaces Elsa.Extensions.Zen.Studio.Extensions)
using Elsa.Extensions.Drools.Studio.Extensions;

// Build the WebAssembly host.
var builder = WebAssemblyHostBuilder.CreateDefault(args);
var configuration = builder.Configuration;

// Register root Blazor components.
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");
builder.RootComponents.RegisterCustomElsaStudioElements();

// Choose authentication provider.
// Supported values: "OpenIdConnect" or "ElsaIdentity" (default).
var authProvider = configuration["Authentication:Provider"];
if (string.IsNullOrWhiteSpace(authProvider))
    authProvider = "ElsaIdentity";

if (!Enum.TryParse<StudioAuthenticationProvider>(authProvider, true, out var selectedAuthProvider))
    throw new InvalidOperationException($"Unsupported authentication provider: {authProvider}");
builder.Services.AddStudioAuthenticationMode(options => options.Provider = selectedAuthProvider);

Type authenticationHandler;

if (authProvider.Equals("ElsaIdentity", StringComparison.OrdinalIgnoreCase))
{
    // Elsa Identity — username/password authenticated against the Elsa backend.
    // Login page served at /login.
    builder.Services.AddElsaIdentity();
    builder.Services.AddElsaIdentityUI();
    authenticationHandler = typeof(ElsaIdentityAuthenticatingApiHttpMessageHandler);
}
else if (authProvider.Equals("OpenIdConnect", StringComparison.OrdinalIgnoreCase))
{
    // OIDC — configure tenant/client IDs in wwwroot/appsettings.json.
    builder.Services.AddOpenIdConnectAuth(options =>
    {
        configuration.GetSection("Authentication:OpenIdConnect").Bind(options);
    });
    authenticationHandler = typeof(OidcAuthenticatingApiHttpMessageHandler);
}
else
{
    throw new InvalidOperationException($"Unsupported Authentication:Provider value '{authProvider}'. Supported values are 'OpenIdConnect' and 'ElsaIdentity'.");
}

// Register backend connection (points to https://localhost:5002 via wwwroot/appsettings.json).
var backendApiConfig = new BackendApiConfig
{
    ConfigureBackendOptions = options => builder.Configuration.GetSection("Backend").Bind(options),
    ConfigureHttpClientBuilder = options => options.AuthenticationHandler = authenticationHandler
};

var localizationConfig = new LocalizationConfig
{
    ConfigureLocalizationOptions = options => configuration.GetSection("Localization").Bind(options)
};

// Register all Studio modules.
builder.Services.AddCore();
builder.Services.AddShell();
builder.Services.AddAuthenticationUI();          // /login page and its services
builder.Services.AddRemoteBackend(backendApiConfig);
builder.Services.AddDashboardModule(backendApiConfig);
builder.Services.AddWorkflowsModule();
builder.Services.AddLocalizationModule(localizationConfig);

// KEY CHANGE: register the Drools Decisions side-panel module.
// This adds a "Drools Decisions" menu item to the Studio sidebar and wires up
// the drools-decision-picker UI hint used by the EvaluateDecision activity block.
builder.Services.AddDroolsDecisionsModule(backendApiConfig);

// Build the application.
var app = builder.Build();

await app.UseElsaLocalization();

// Run each registered startup task (e.g. feature warm-up tasks).
var startupTaskRunner = app.Services.GetRequiredService<IStartupTaskRunner>();
await startupTaskRunner.RunStartupTasksAsync();

// Run the WebAssembly application.
await app.RunAsync();
