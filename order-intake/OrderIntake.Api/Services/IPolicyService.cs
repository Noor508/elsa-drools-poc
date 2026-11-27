using OrderIntake.Api.Controllers;

namespace OrderIntake.Api.Services;

public interface IPolicyService
{
    Task<List<TitlePolicySummary>> GetPoliciesAsync(Guid orderId);
    Task<TitlePolicySummary> CreatePolicyAsync(Guid orderId, CreatePolicyRequest req);
    Task<object> IssuePolicyAsync(Guid orderId, long policyId);
}
