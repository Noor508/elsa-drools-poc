using OrderIntake.Api.Controllers;

namespace OrderIntake.Api.Services;

public interface ISettlementService
{
    Task<SettlementStatementResponse?> GetStatementAsync(Guid orderId);
    Task<SettlementStatementResponse> CreateStatementAsync(Guid orderId, CreateSettlementRequest req);
    Task<object> ReconcileAsync(Guid orderId, ReconcileRequest req);
}
