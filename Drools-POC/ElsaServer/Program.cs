using Elsa.Persistence.EFCore.Extensions;
using Elsa.Persistence.EFCore.Modules.Identity;
using Elsa.Persistence.EFCore.Modules.Management;
using Elsa.Persistence.EFCore.Modules.Runtime;
using Elsa.Extensions;
using Elsa.Extensions.Drools.Endpoints;
using Elsa.Extensions.Drools.Features;
using Elsa.Extensions.NCS.Features;
using Elsa.ServiceBus.MassTransit.Extensions;
using Elsa.Tenants.AspNetCore;
using Elsa.Tenants.Extensions;
using ElsaServer;
using ElsaServer.Messages;
using NCS.Contracts.Messaging;

var builder = WebApplication.CreateBuilder(args);
var identityTokenSection = builder.Configuration.GetSection("Identity:Tokens");
var adminUserName = builder.Configuration["Identity:Bootstrap:UserName"]
    ?? throw new InvalidOperationException("Identity:Bootstrap:UserName is required.");
var adminPassword = builder.Configuration["Identity:Bootstrap:Password"]
    ?? throw new InvalidOperationException("Identity:Bootstrap:Password is required.");

builder.Services.AddElsa(elsa =>
{
    // EF Core persistence — Elsa workflows stored in this project's own elsa.sqlite.db.
    elsa.UseWorkflowManagement(management => management.UseEntityFrameworkCore(ef => ef.UseSqlite()));
    elsa.UseWorkflowRuntime(runtime => runtime.UseEntityFrameworkCore(ef => ef.UseSqlite()));

    // JWT identity — own admin credentials, stored in this project's user secrets.
    elsa.UseIdentity(identity =>
    {
        identity.TokenOptions += options => identityTokenSection.Bind(options);
        identity.UseEntityFrameworkCore(ef => ef.UseSqlite());
        identity.UseDefaultAdmin(admin => admin
            .WithAdminUserName(adminUserName)
            .WithAdminPassword(adminPassword)
            .WithAdminRoleName("admin")
            .WithAdminRolePermissions(new List<string> { "*" }));
    });

    elsa.UseDefaultAuthentication();
    elsa.UseWorkflowsApi();
    elsa.UseDashboardApi();
    elsa.UseWorkflowRuntimeDashboard();
    elsa.UseRealTimeWorkflows();
    elsa.UseJavaScript(options => options.AllowClrAccess = true);

    // HTTP base URL — Elsa Server runs on port 5115.
    elsa.UseHttp(options => options.ConfigureHttpOptions = httpOptions => httpOptions.BaseUrl = new("http://localhost:5115"));

    elsa.UseScheduling();

    // Multitenancy — same resolver pipeline as the GoRules POC.
    // TenantResolutionPipelineBuilder.Build() reverses the append order,
    // so append lowest-priority first: Fallback < Claims < Header.
    builder.Services.AddHttpContextAccessor();
    elsa.UseTenants(tenants =>
    {
        tenants.ConfigureMultitenancy(options => options.TenantResolverPipelineBuilder
            .Append<FallbackTenantResolver>()
            .Append<ClaimsTenantResolver>()
            .Append<HeaderTenantResolver>());
        tenants.UseConfigurationBasedTenantsProvider(options => builder.Configuration.GetSection("Multitenancy").Bind(options));
    });

    // Drools/Kogito decision engine.
    // Replaces GoRules.Zen. DroolsDecisionEngine calls Kogito via HTTP.
    // Kogito base URL is configured via "Kogito:BaseUrl" in appsettings.json.
    // The SQLite connection string for decision metadata is configured via "Drools:ConnectionString".
    var droolsConnectionString = ResolveDroolsConnectionString(
        builder.Configuration["Drools:ConnectionString"],
        builder.Environment.ContentRootPath);

    elsa.UseDroolsDecisions(drools => drools.UseEntityFrameworkCoreStore(db =>
        Microsoft.EntityFrameworkCore.SqliteDbContextOptionsBuilderExtensions.UseSqlite(db, droolsConnectionString)));

    // NCS TitleFlow custom activities — registers the "NCS" tab in Elsa Studio.
    // Base URL for NCS API is configured via "NCS:BaseUrl" in appsettings.json (default: http://localhost:5100).
    elsa.UseNcsActivities();

    // Workflow definitions — same 5 workflows as the GoRules POC.
    elsa.AddWorkflowsFrom<Program>();

    // MassTransit over RabbitMQ — same message types, same connection string.
    elsa.UseMassTransit(massTransit =>
    {
        massTransit.AddMessageType<OrderSubmitted>();
        massTransit.AddMessageType<OrderApproved>();
        massTransit.AddMessageType<OrderRejected>();
        // NCS Order Intake completion event — published by PublishOrderIntakeCompleteActivity.
        // Consumer sends email notification to the customer contact.
        // NCS Order Intake completion event — published by PublishOrderIntakeCompleteActivity.
        // Email is handled by NCS API's own consumer; Elsa only publishes the event.
        massTransit.AddMessageType<OrderIntakeCompleteMessage>();

        var rabbitMqConnectionString = builder.Configuration["MassTransit:RabbitMq:ConnectionString"]
            ?? throw new InvalidOperationException("MassTransit:RabbitMq:ConnectionString is required.");
        massTransit.UseRabbitMq(rabbitMqConnectionString);
    });
});

// Seeds the DMN decision records into SQLite on first run.
builder.Services.AddStartupTask<DroolsDecisionSeederStartupTask>();

// Auto-imports workflow JSON files from workflows/ into Elsa after startup.
// Runs as a BackgroundService (not IStartupTask) so Elsa's HTTP API is available.
builder.Services.AddStartupTask<WorkflowSeederStartupTask>(); // no-op shim kept for compat
builder.Services.AddHostedService<WorkflowSeederHostedService>();

// CORS — allow Elsa Studio (port 6002) to call this server.
builder.Services.AddCors(cors => cors
    .AddDefaultPolicy(policy => policy
        .AllowAnyOrigin()
        .AllowAnyHeader()
        .AllowAnyMethod()
        .WithExposedHeaders("x-elsa-workflow-instance-id")));

builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseCors();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseTenants();
app.MapWorkflowsApi();
app.MapDroolsDecisionEndpoints(); // Replaces MapZenDecisionEndpoints
app.UseWorkflows();

// NCS step-resume endpoints — dispatch events directly to the suspended main workflow instance.
// Replaces the 4 step helper Elsa workflows so only ONE instance is created per order.
app.MapNcsOrderIntakeStepEndpoints();
app.UseWorkflowsSignalRHubs();

app.Run();

// Resolves the Drools SQLite connection string.
// Falls back to elsa.sqlite.db in the content root if not configured.
static string ResolveDroolsConnectionString(string? configuredConnectionString, string contentRootPath)
{
    const string dataSourcePrefix = "Data Source=";

    if (string.IsNullOrWhiteSpace(configuredConnectionString))
        return $"{dataSourcePrefix}{Path.Combine(contentRootPath, "elsa.sqlite.db")}";

    if (!configuredConnectionString.StartsWith(dataSourcePrefix, StringComparison.OrdinalIgnoreCase))
        return configuredConnectionString;

    var dataSource = configuredConnectionString[dataSourcePrefix.Length..];
    if (Path.IsPathRooted(dataSource))
        return configuredConnectionString;

    return $"{dataSourcePrefix}{Path.Combine(contentRootPath, dataSource)}";
}
