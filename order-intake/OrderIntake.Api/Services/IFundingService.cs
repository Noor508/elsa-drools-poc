using OrderIntake.Api.Controllers;

namespace OrderIntake.Api.Services;

public interface IFundingService
{
    Task<List<FundingRecordSummary>> GetFundingAsync(Guid orderId);
    Task<FundingRecordSummary> CreateFundingRecordAsync(Guid orderId, CreateFundingRequest req);
    Task<object> ReceiveWireAsync(Guid orderId, long fundingId, ReceiveWireRequest req);
    Task<object> ConfirmGoodFundsAsync(Guid orderId, long fundingId);
}
