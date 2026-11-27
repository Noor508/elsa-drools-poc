using OrderIntake.Api.Controllers;

namespace OrderIntake.Api.Services;

public interface IReconciliationService
{
    Task<FileReconciliationResponse?> GetReconciliationAsync(Guid orderId);
    Task<FileReconciliationResponse> StartReconciliationAsync(Guid orderId);
    Task<object> CloseFileAsync(Guid orderId, CloseFileRequest req);
    Task<ClosureReadinessResponse> GetClosureReadinessAsync(Guid orderId);
}
