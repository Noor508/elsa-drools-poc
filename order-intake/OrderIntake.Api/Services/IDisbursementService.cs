using OrderIntake.Api.Controllers;

namespace OrderIntake.Api.Services;

public interface IDisbursementService
{
    Task<List<DisbursementSummary>> GetDisbursementsAsync(Guid orderId);
    Task<DisbursementSummary> CreateDisbursementAsync(Guid orderId, CreateDisbursementRequest req);
    Task<object> AuthorizeAsync(Guid orderId, long disbursementId);
    Task<object> CompleteAsync(Guid orderId, long disbursementId, CompleteDisbursementRequest req);
}
