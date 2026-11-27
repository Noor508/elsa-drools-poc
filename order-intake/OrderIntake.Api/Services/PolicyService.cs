using OrderIntake.Api.Controllers;
using OrderIntake.Api.Middleware;
using OrderIntake.Api.Models;
using OrderIntake.Api.Repositories;

namespace OrderIntake.Api.Services;

public class PolicyService(
    IPolicyRepository policyRepo,
    IRecordingRepository recordingRepo,
    IOrderRepository orderRepo,
    ILogger<PolicyService> logger) : IPolicyService
{
    public async Task<List<TitlePolicySummary>> GetPoliciesAsync(Guid orderId)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");
        var policies = await policyRepo.GetByOrderAsync(order.Id);
        return policies.Select(ToSummary).ToList();
    }

    public async Task<TitlePolicySummary> CreatePolicyAsync(Guid orderId, CreatePolicyRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");

        var recording = await recordingRepo.GetLatestByOrderAsync(order.Id);
        if (recording is null || recording.Status != RecordingStatus.Recorded)
            throw new NcsBusinessRuleException("RULE-42",
                "Policy cannot be issued: recording has not been confirmed. " +
                "The deed and mortgage must be recorded before a title policy is issued.");

        var openRequirements = await policyRepo.GetOpenRequirementsAsync(order.Id);
        if (openRequirements.Count > 0)
            throw new NcsBusinessRuleException("RULE-42",
                $"Policy cannot be issued: {openRequirements.Count} Schedule B-I requirement(s) " +
                "are not yet cleared or waived. All requirements must be satisfied before issuance.");

        var settlementDate = req.SettlementDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var biDate = req.BiRequirementsSatisfiedDate ?? settlementDate;
        var laterDate = settlementDate > biDate ? settlementDate : biDate;
        var deadline = laterDate.AddDays(30);

        var policy = new TitlePolicy
        {
            OrderId = order.Id,
            PolicyNumber = GeneratePolicyNumber(req.PolicyType),
            Status = PolicyStatus.ReadyToIssue,
            PolicyType = req.PolicyType,
            InsuredAmount = req.InsuredAmount,
            InsuredName = req.InsuredName,
            LegalDescription = req.LegalDescription,
            PolicyForm = req.PolicyForm ?? "ALTA 2006",
            SettlementDate = settlementDate,
            BiRequirementsSatisfiedDate = biDate,
            IssuanceDeadline = deadline,
            StewartConnectJacketId = req.StewartConnectJacketId
        };

        foreach (var end in req.Endorsements)
        {
            policy.Endorsements.Add(new PolicyEndorsement
            {
                EndorsementCode = end.Code,
                EndorsementName = end.Name,
                Premium = end.Premium,
                IsAttached = false
            });
        }

        await policyRepo.AddAsync(policy);
        await policyRepo.SaveAsync();

        logger.LogInformation("Policy {PolicyNumber} created for order {OrderNumber}. Deadline: {Deadline}",
            policy.PolicyNumber, order.OrderNumber, deadline);

        return ToSummary(policy);
    }

    public async Task<object> IssuePolicyAsync(Guid orderId, long policyId)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");
        var policy = await policyRepo.GetByIdAsync(policyId, order.Id);
        if (policy is null) throw new NcsNotFoundException($"Policy {policyId} not found");

        if (policy.Status == PolicyStatus.Issued)
            throw new NcsValidationException("Policy is already issued");

        if (policy.IssuanceDeadline.HasValue && DateOnly.FromDateTime(DateTime.UtcNow) > policy.IssuanceDeadline.Value)
            logger.LogWarning("PAST DEADLINE: Policy {PolicyNumber} being issued after 30-day deadline ({Deadline})",
                policy.PolicyNumber, policy.IssuanceDeadline.Value);

        foreach (var end in policy.Endorsements) end.IsAttached = true;

        policy.Status = PolicyStatus.Issued;
        policy.IssuedAtUtc = DateTime.UtcNow;
        policy.StewartConnectStatus = "Issued";
        policy.UpdatedAtUtc = DateTime.UtcNow;
        orderRepo.AdvanceStatus(order, OrderStatus.PolicyIssued);
        await policyRepo.SaveAsync();

        logger.LogInformation("Policy {PolicyNumber} ISSUED for order {OrderNumber}", policy.PolicyNumber, order.OrderNumber);
        return new { message = "Policy issued", policyNumber = policy.PolicyNumber, issuedAt = policy.IssuedAtUtc };
    }

    private static string GeneratePolicyNumber(PolicyType type)
    {
        var prefix = type switch
        {
            PolicyType.OwnersPolicy => "OP",
            PolicyType.LoanPolicy => "LP",
            PolicyType.Simultaneous => "SIM",
            _ => "POL"
        };
        return $"{prefix}-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..8].ToUpper()}";
    }

    private static TitlePolicySummary ToSummary(TitlePolicy p) =>
        new(p.Id, p.PolicyNumber, p.Status.ToString(), p.PolicyType.ToString(),
            p.InsuredName, p.InsuredAmount, p.PolicyForm,
            p.SettlementDate, p.IssuanceDeadline,
            p.IssuedAtUtc, p.StewartConnectJacketId,
            p.Endorsements.Count, p.Endorsements.Count(e => e.IsAttached));
}
