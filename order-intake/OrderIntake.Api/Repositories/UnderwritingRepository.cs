using Microsoft.EntityFrameworkCore;
using OrderIntake.Api.Data;
using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public class UnderwritingRepository(AppDbContext db) : IUnderwritingRepository
{
    public Task<UnderwritingReview?> GetByOrderAsync(long orderId) =>
        db.UnderwritingReviews.FirstOrDefaultAsync(r => r.OrderId == orderId);

    public Task<UnderwritingReview?> GetByOrderWithRequirementsAsync(long orderId) =>
        db.UnderwritingReviews.Include(r => r.Requirements).FirstOrDefaultAsync(r => r.OrderId == orderId);

    public Task<bool> ExistsByOrderAsync(long orderId) =>
        db.UnderwritingReviews.AnyAsync(r => r.OrderId == orderId);

    public Task<UnderwritingRequirement?> GetRequirementAsync(long reqId, long reviewId) =>
        db.UnderwritingRequirements.FirstOrDefaultAsync(r => r.Id == reqId && r.ReviewId == reviewId);

    public async Task AddAsync(UnderwritingReview review) => await db.UnderwritingReviews.AddAsync(review);

    public async Task AddRequirementAsync(UnderwritingRequirement requirement) => await db.UnderwritingRequirements.AddAsync(requirement);

    public Task SaveAsync() => db.SaveChangesAsync();
}
