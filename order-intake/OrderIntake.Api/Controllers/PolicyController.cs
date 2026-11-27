using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderIntake.Api.Models;
using OrderIntake.Api.Services;

namespace OrderIntake.Api.Controllers;

[ApiController]
[Route("api/orders/{orderId:guid}/policy")]
[Authorize]
[Tags("Stage 16 — Policy Issuance")]
public class PolicyController(IPolicyService policyService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<TitlePolicySummary>>> GetPolicies(Guid orderId) =>
        Ok(await policyService.GetPoliciesAsync(orderId));

    [HttpPost]
    [Authorize(Roles = "Admin,TitleOfficer,Manager,Underwriter")]
    public async Task<ActionResult<TitlePolicySummary>> CreatePolicy(
        Guid orderId, [FromBody] CreatePolicyRequest req)
    {
        var policy = await policyService.CreatePolicyAsync(orderId, req);
        return CreatedAtAction(nameof(GetPolicies), new { orderId }, policy);
    }

    [HttpPost("{policyId:long}/issue")]
    [Authorize(Roles = "Admin,TitleOfficer,Manager")]
    public async Task<IActionResult> IssuePolicy(Guid orderId, long policyId) =>
        Ok(await policyService.IssuePolicyAsync(orderId, policyId));
}

public record CreatePolicyRequest(
    PolicyType PolicyType,
    decimal InsuredAmount,
    string? InsuredName,
    string? LegalDescription,
    string? PolicyForm,
    DateOnly? SettlementDate,
    DateOnly? BiRequirementsSatisfiedDate,
    string? StewartConnectJacketId,
    List<EndorsementRequest> Endorsements);

public record EndorsementRequest(string Code, string Name, decimal Premium);

public record TitlePolicySummary(
    long Id, string PolicyNumber, string Status, string PolicyType,
    string? InsuredName, decimal InsuredAmount, string? PolicyForm,
    DateOnly? SettlementDate, DateOnly? IssuanceDeadline,
    DateTime? IssuedAt, string? StewartConnectJacketId,
    int TotalEndorsements, int AttachedEndorsements);
