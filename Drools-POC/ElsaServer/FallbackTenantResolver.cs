using Elsa.Common.Multitenancy;
using Microsoft.Extensions.Configuration;

namespace ElsaServer;

/// <summary>
/// Last-resort tenant resolver: when neither the "X-Tenant-Id" header nor the caller's claims
/// identify a tenant — which is always the case for the login request itself, since no token
/// exists yet — fall back to the tenant configured under "Multitenancy:DefaultTenantId"
/// (see appsettings.json). This resolver is appended LAST in the tenant resolver pipeline, and
/// Elsa's pipeline uses the first successful resolution, so it can never override an explicit
/// header- or claims-based tenant.
/// </summary>
public class FallbackTenantResolver(IConfiguration configuration) : TenantResolverBase
{
    protected override TenantResolverResult Resolve(TenantResolverContext context)
    {
        var fallbackTenantId = configuration["Multitenancy:DefaultTenantId"];
        return string.IsNullOrWhiteSpace(fallbackTenantId) ? Unresolved() : Resolved(fallbackTenantId);
    }
}
