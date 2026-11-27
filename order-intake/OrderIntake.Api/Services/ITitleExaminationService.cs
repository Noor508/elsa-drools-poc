using OrderIntake.Api.Requests;

namespace OrderIntake.Api.Services;

public interface ITitleExaminationService
{
    Task<object> GetAsync(Guid orderId);
    Task<object> CreateAsync(Guid orderId, CreateExaminationRequest req);
    Task<object> UpdateAsync(Guid orderId, UpdateExaminationRequest req);
    Task<object> AddFindingAsync(Guid orderId, AddFindingRequest req);
    Task<List<object>> GetFindingsAsync(Guid orderId);
    Task<object> UpdateFindingAsync(Guid orderId, long findingId, UpdateFindingRequest req);
}
