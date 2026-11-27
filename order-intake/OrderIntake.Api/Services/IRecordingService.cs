using OrderIntake.Api.Controllers;

namespace OrderIntake.Api.Services;

public interface IRecordingService
{
    Task<List<RecordingOrderSummary>> GetRecordingsAsync(Guid orderId);
    Task<RecordingOrderSummary> SubmitRecordingAsync(Guid orderId, SubmitRecordingRequest req);
    Task<object> ConfirmRecordingAsync(Guid orderId, long recordingId, ConfirmRecordingRequest req);
    Task<object> RejectRecordingAsync(Guid orderId, long recordingId, RejectRecordingRequest req);
}
