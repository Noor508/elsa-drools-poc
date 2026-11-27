using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public interface IUnderwritingRepository
{
    Task<UnderwritingReview?> GetByOrderAsync(long orderId);
    Task<UnderwritingReview?> GetByOrderWithRequirementsAsync(long orderId);
    Task<bool> ExistsByOrderAsync(long orderId);
    Task<UnderwritingRequirement?> GetRequirementAsync(long reqId, long reviewId);
    Task AddAsync(UnderwritingReview review);
    Task AddRequirementAsync(UnderwritingRequirement requirement);
    Task SaveAsync();
}
