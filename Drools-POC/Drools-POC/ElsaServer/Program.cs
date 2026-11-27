using Elsa.Persistence.EFCore.Extensions;
using Elsa.Persistence.EFCore.Modules.Identity;
using Elsa.Persistence.EFCore.Modules.Management;
using Elsa.Persistence.EFCore.Modules.Runtime;
using Elsa.Extensions;
using Elsa.Extensions.Drools.Endpoints;
using Elsa.Extensions.Drools.Features;
using Elsa.ServiceBus.MassTransit.Extensions;
using Elsa.Tenants.AspNetCore;
using Elsa.Tenants.Extensions;
using ElsaServer;
using ElsaServer.Messages;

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

    // HTTP base URL — port 5002 (separate from GoRules POC on 5001).
    elsa.UseHttp(options => options.ConfigureHttpOptions = httpOptions => httpOptions.BaseUrl = new("https://localhost:5002"));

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

    // Workflow definitions — same 5 workflows as the GoRules POC.
    elsa.AddWorkflowsFrom<Program>();

    // MassTransit over RabbitMQ — same message types, same connection string.
    elsa.UseMassTransit(massTransit =>
    {
        massTransit.AddMessageType<OrderSubmitted>();
        massTransit.AddMessageType<OrderApproved>();
        massTransit.AddMessageType<OrderRejected>();

        var rabbitMqConnectionString = builder.Configuration["MassTransit:RabbitMq:ConnectionString"]
            ?? throw new InvalidOperationException("MassTransit:RabbitMq:ConnectionString is required.");
        massTransit.UseRabbitMq(rabbitMqConnectionString);
    });
});

// Seeds the DMN decision records into SQLite on first run.
// Reads greeting.dmn and DiscountTable.dmn from the decisions/ folder.
builder.Services.AddStartupTask<DroolsDecisionSeederStartupTask>();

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
