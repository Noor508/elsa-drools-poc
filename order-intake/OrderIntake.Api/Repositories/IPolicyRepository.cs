using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public interface IPolicyRepository
{
    Task<List<TitlePolicy>> GetByOrderAsync(long orderId);
    Task<TitlePolicy?> GetByIdAsync(long policyId, long orderId);
    Task<TitlePolicy?> GetIssuedByOrderAsync(long orderId);
    Task<List<CommitmentScheduleBItem>> GetOpenRequirementsAsync(long orderId);
    Task<RecordingOrder?> GetLatestRecordingAsync(long orderId);
    Task AddAsync(TitlePolicy policy);
    Task SaveAsync();
}
