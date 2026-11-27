using OrderIntake.Api.Middleware;
using OrderIntake.Api.Models;
using OrderIntake.Api.Repositories;
using OrderIntake.Api.Requests;

namespace OrderIntake.Api.Services;

public class UnderwritingService(IUnderwritingRepository uwRepo, IOrderRepository orderRepo) : IUnderwritingService
{
    public async Task<object> GetAsync(Guid orderId)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException("Order not found");
        var review = await uwRepo.GetByOrderWithRequirementsAsync(order.Id);
        if (review is null) throw new NcsNotFoundException("No underwriting review created yet");
        return ToResponse(review);
    }

    public async Task<object> CreateAsync(Guid orderId, CreateUnderwritingReviewRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException("Order not found");
        if (await uwRepo.ExistsByOrderAsync(order.Id)) throw new NcsValidationException("Underwriting review already exists for this order");

        var review = new UnderwritingReview
        {
            OrderId = order.Id,
            UnderwriterName = req.UnderwriterName,
            RiskSummary = req.RiskSummary,
            LiabilityAboveThreshold = req.LiabilityAboveThreshold,
            LiabilityAmount = req.LiabilityAmount,
            Status = req.LiabilityAboveThreshold ? UnderwritingStatus.Escalated : UnderwritingStatus.InProgress
        };

        await uwRepo.AddAsync(review);
        orderRepo.AdvanceStatus(order, OrderStatus.UnderwritingInProgress);
        order.UpdatedAtUtc = DateTime.UtcNow;
        await uwRepo.SaveAsync();
        return ToResponse(review);
    }

    public async Task<object> UpdateAsync(Guid orderId, UpdateUnderwritingReviewRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException("Order not found");
        var review = await uwRepo.GetByOrderWithRequirementsAsync(order.Id);
        if (review is null) throw new NcsNotFoundException("No underwriting review found");

        var openReqs = review.Requirements.Count(r => r.Status == UnderwritingRequirementStatus.Open);
        if ((req.Status == UnderwritingStatus.Approved || req.Status == UnderwritingStatus.ConditionalApproval) && openReqs > 0)
            return new { error = $"Cannot approve — {openReqs} requirement(s) still open" };

        review.Status = req.Status;
        if (req.RiskSummary is not null) review.RiskSummary = req.RiskSummary;
        if (req.ApprovalNotes is not null) review.ApprovalNotes = req.ApprovalNotes;
        review.ReviewedAtUtc = DateTime.UtcNow;
        review.UpdatedAtUtc = DateTime.UtcNow;

        if (req.Status == UnderwritingStatus.Approved || req.Status == UnderwritingStatus.ConditionalApproval)
        {
            review.ApprovedAtUtc = DateTime.UtcNow;
            orderRepo.AdvanceStatus(order, OrderStatus.UnderwritingApproved);
        }

        order.UpdatedAtUtc = DateTime.UtcNow;
        await uwRepo.SaveAsync();
        return ToResponse(review);
    }

    public async Task<object> AddRequirementAsync(Guid orderId, AddUnderwritingRequirementRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException("Order not found");
        var review = await uwRepo.GetByOrderWithRequirementsAsync(order.Id);
        if (review is null) throw new NcsNotFoundException("Create underwriting review first");

        var requirement = new UnderwritingRequirement
        {
            ReviewId = review.Id,
            Description = req.Description,
            AssignedTo = req.AssignedTo,
            DueDate = req.DueDate,
            Status = UnderwritingRequirementStatus.Open
        };

        await uwRepo.AddRequirementAsync(requirement);
        review.UpdatedAtUtc = DateTime.UtcNow;
        await uwRepo.SaveAsync();
        return ToReqResponse(requirement);
    }

    public async Task<List<object>> GetRequirementsAsync(Guid orderId)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException("Order not found");
        var review = await uwRepo.GetByOrderWithRequirementsAsync(order.Id);
        if (review is null) return [];
        return review.Requirements.Select(r => (object)ToReqResponse(r)).ToList();
    }

    public async Task<object> UpdateRequirementAsync(Guid orderId, long reqId, UpdateUnderwritingRequirementRequest payload)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException("Order not found");
        var review = await uwRepo.GetByOrderAsync(order.Id);
        if (review is null) throw new NcsNotFoundException("No underwriting review found");
        var req = await uwRepo.GetRequirementAsync(reqId, review.Id);
        if (req is null) throw new NcsNotFoundException("Requirement not found");

        req.Status = payload.Status;
        req.ResolutionNotes = payload.ResolutionNotes;
        req.UpdatedAtUtc = DateTime.UtcNow;
        if (payload.Status == UnderwritingRequirementStatus.Cleared) req.ClearedAtUtc = DateTime.UtcNow;
        review.UpdatedAtUtc = DateTime.UtcNow;
        await uwRepo.SaveAsync();
        return ToReqResponse(req);
    }

    private static object ToResponse(UnderwritingReview r) => new
    {
        r.Id, Status = r.Status.ToString(), r.UnderwriterName, r.RiskSummary, r.ApprovalNotes,
        r.LiabilityAboveThreshold, r.LiabilityAmount, r.ReviewedAtUtc, r.ApprovedAtUtc,
        r.CreatedAtUtc, r.UpdatedAtUtc,
        OpenRequirements = r.Requirements.Count(req => req.Status == UnderwritingRequirementStatus.Open),
        TotalRequirements = r.Requirements.Count,
        Requirements = r.Requirements.Select(ToReqResponse)
    };

    private static object ToReqResponse(UnderwritingRequirement r) => new
    {
        r.Id, Status = r.Status.ToString(), r.Description, r.AssignedTo, r.DueDate,
        r.ResolutionNotes, r.ClearedAtUtc, r.CreatedAtUtc, r.UpdatedAtUtc
    };
}
