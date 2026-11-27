using OrderIntake.Api.Requests;

namespace OrderIntake.Api.Services;

public interface IUnderwritingService
{
    Task<object> GetAsync(Guid orderId);
    Task<object> CreateAsync(Guid orderId, CreateUnderwritingReviewRequest req);
    Task<object> UpdateAsync(Guid orderId, UpdateUnderwritingReviewRequest req);
    Task<object> AddRequirementAsync(Guid orderId, AddUnderwritingRequirementRequest req);
    Task<List<object>> GetRequirementsAsync(Guid orderId);
    Task<object> UpdateRequirementAsync(Guid orderId, long reqId, UpdateUnderwritingRequirementRequest payload);
}
