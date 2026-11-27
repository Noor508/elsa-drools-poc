using Elsa.Common.Multitenancy;
using Microsoft.AspNetCore.Http;

namespace ElsaServer;

/// <summary>
/// Resolves the current tenant from the "tenantid" claim embedded in the caller's JWT. This allows
/// authenticated clients (such as Elsa Studio) to reach tenant-scoped data without having to send an
/// explicit "X-Tenant-Id" header, since the token already carries the tenant the user belongs to.
/// </summary>
public class ClaimsTenantResolver(IHttpContextAccessor httpContextAccessor) : TenantResolverBase
{
    private const string TenantIdClaimType = "http://schemas.microsoft.com/identity/claims/tenantid";

    protected override TenantResolverResult Resolve(TenantResolverContext context)
    {
        var tenantId = httpContextAccessor.HttpContext?.User?.FindFirst(TenantIdClaimType)?.Value;
        return string.IsNullOrWhiteSpace(tenantId) ? Unresolved() : AutoResolve(tenantId);
    }
}
