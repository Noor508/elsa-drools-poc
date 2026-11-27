using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public interface ICommitmentRepository
{
    Task<TitleCommitment?> GetByOrderAsync(long orderId);
    Task<TitleCommitment?> GetByOrderWithItemsAsync(long orderId);
    Task<bool> ExistsByOrderAsync(long orderId);
    Task<List<CommitmentScheduleBItem>> GetScheduleBItemsAsync(long orderId, ScheduleBType? type);
    Task<CommitmentScheduleBItem?> GetScheduleBItemAsync(long itemId, long commitmentId);
    Task AddAsync(TitleCommitment commitment);
    Task AddScheduleBItemAsync(CommitmentScheduleBItem item);
    Task SaveAsync();
}
