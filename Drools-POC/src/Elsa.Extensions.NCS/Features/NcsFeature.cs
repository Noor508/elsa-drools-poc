using Elsa.Extensions.NCS.Client;
using Elsa.Features.Abstractions;
using Elsa.Features.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Elsa.Extensions.NCS.Features;

/// <summary>
/// Elsa feature that registers all NCS TitleFlow activities into the DI container.
///
/// WHAT THIS REGISTERS:
///   1. All NCS activities (CreateOrder, AddParties, AddProperty, AddLoan, SubmitOrder,
///      PublishOrderIntakeComplete) — appear in Studio under the "NCS" tab.
///   2. NcsApiClient — typed HTTP wrapper for the NCS REST API.
///   3. Named HttpClient "NCS" configured with BaseAddress from "NCS:BaseUrl" (default: http://localhost:5100).
///
/// USAGE IN Program.cs:
///   elsa.UseNcsActivities();
///   // Optional override:
///   elsa.UseNcsActivities(ncs => ncs.WithNcsBaseUrl("http://my-ncs-api:5100"));
/// </summary>
public class NcsFeature(IModule module) : FeatureBase(module)
{
    private string _ncsBaseUrl = "http://localhost:5100";

    public NcsFeature WithNcsBaseUrl(string baseUrl)
    {
        _ncsBaseUrl = baseUrl.TrimEnd('/');
        return this;
    }

    public override void Configure()
    {
        // Registers all classes with [Activity] attribute in this assembly into Elsa's palette.
        Module.AddActivitiesFrom<NcsFeature>();
    }

    public override void Apply()
    {
        // Named HttpClient "NCS" → NCS API base URL.
        // Reads from configuration first; falls back to the value set by WithNcsBaseUrl().
        Services.AddHttpClient("NCS", (sp, client) =>
        {
            var config = sp.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>();
            var baseUrl = config["NCS:BaseUrl"] ?? _ncsBaseUrl;
            client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
        });

        // NcsApiClient wraps the named HttpClient.
        Services.AddScoped<NcsApiClient>();
    }
}

public static class NcsFeatureExtensions
{
    public static IModule UseNcsActivities(this IModule module, Action<NcsFeature>? configure = null)
    {
        module.Configure(configure);
        return module;
    }
}
