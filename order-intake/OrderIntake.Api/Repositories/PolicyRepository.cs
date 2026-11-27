using Microsoft.EntityFrameworkCore;
using OrderIntake.Api.Data;
using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public class PolicyRepository(AppDbContext db) : IPolicyRepository
{
    public Task<List<TitlePolicy>> GetByOrderAsync(long orderId) =>
        db.TitlePolicies.Include(p => p.Endorsements).Where(p => p.OrderId == orderId).ToListAsync();

    public Task<TitlePolicy?> GetByIdAsync(long policyId, long orderId) =>
        db.TitlePolicies.Include(p => p.Endorsements)
            .FirstOrDefaultAsync(p => p.Id == policyId && p.OrderId == orderId);

    public Task<TitlePolicy?> GetIssuedByOrderAsync(long orderId) =>
        db.TitlePolicies.FirstOrDefaultAsync(p => p.OrderId == orderId && p.Status == PolicyStatus.Issued);

    public Task<List<CommitmentScheduleBItem>> GetOpenRequirementsAsync(long orderId) =>
        db.CommitmentScheduleBItems
            .Include(i => i.Commitment)
            .Where(i => i.Commitment.OrderId == orderId
                && i.Type == ScheduleBType.Requirement
                && i.Status != ScheduleBItemStatus.Cleared
                && i.Status != ScheduleBItemStatus.Waived)
            .ToListAsync();

    public Task<RecordingOrder?> GetLatestRecordingAsync(long orderId) =>
        db.RecordingOrders.OrderByDescending(r => r.CreatedAtUtc).FirstOrDefaultAsync(r => r.OrderId == orderId);

    public async Task AddAsync(TitlePolicy policy) => await db.TitlePolicies.AddAsync(policy);

    public Task SaveAsync() => db.SaveChangesAsync();
}
