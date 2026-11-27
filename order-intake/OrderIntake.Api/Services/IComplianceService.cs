using OrderIntake.Api.Requests;

namespace OrderIntake.Api.Services;

public interface IComplianceService
{
    Task<List<object>> GetAllAsync(Guid orderId);
    Task<object> StartScreeningAsync(Guid orderId, StartScreeningRequest req);
    Task<object> UpdateResultAsync(Guid orderId, long screeningId, UpdateScreeningRequest req);
}
