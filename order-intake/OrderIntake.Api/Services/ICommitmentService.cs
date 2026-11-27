using OrderIntake.Api.Models;
using OrderIntake.Api.Requests;

namespace OrderIntake.Api.Services;

public interface ICommitmentService
{
    Task<object> GetAsync(Guid orderId);
    Task<object> CreateAsync(Guid orderId, CreateCommitmentRequest req);
    Task<object> UpdateAsync(Guid orderId, UpdateCommitmentRequest req);
    Task<object> AddScheduleBItemAsync(Guid orderId, AddScheduleBItemRequest req);
    Task<List<object>> GetScheduleBAsync(Guid orderId, ScheduleBType? type);
    Task<object> UpdateScheduleBItemAsync(Guid orderId, long itemId, UpdateScheduleBItemRequest req);
}
