using OrderIntake.Api.Controllers;
using OrderIntake.Api.Middleware;
using OrderIntake.Api.Models;
using OrderIntake.Api.Repositories;

namespace OrderIntake.Api.Services;

public class RecordingService(IRecordingRepository recordingRepo, IOrderRepository orderRepo, ILogger<RecordingService> logger) : IRecordingService
{
    public async Task<List<RecordingOrderSummary>> GetRecordingsAsync(Guid orderId)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");
        var recordings = await recordingRepo.GetByOrderAsync(order.Id);
        return recordings.Select(ToSummary).ToList();
    }

    public async Task<RecordingOrderSummary> SubmitRecordingAsync(Guid orderId, SubmitRecordingRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");

        var branch = req.ClosingBranch ?? DetermineClosingBranch(req.StateCode ?? order.State);

        var recording = new RecordingOrder
        {
            OrderId = order.Id,
            RecordingNumber = GenerateRecordingNumber(),
            Status = RecordingStatus.Submitted,
            ClosingBranch = branch,
            CountyName = req.CountyName,
            StateCode = req.StateCode ?? order.State,
            SubmittedAtUtc = DateTime.UtcNow,
            CscSubmissionId = req.CscSubmissionId,
            CscStatus = req.CscSubmissionId != null ? "Submitted" : null,
            UccFilingRequired = req.UccFilingRequired,
            Notes = req.Notes
        };

        await recordingRepo.AddAsync(recording);
        orderRepo.AdvanceStatus(order, OrderStatus.RecordingSubmitted);
        await recordingRepo.SaveAsync();

        logger.LogInformation("Recording submitted for order {OrderNumber}. Branch: {Branch}. County: {County}",
            order.OrderNumber, branch, req.CountyName);

        return ToSummary(recording);
    }

    public async Task<object> ConfirmRecordingAsync(Guid orderId, long recordingId, ConfirmRecordingRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");
        var recording = await recordingRepo.GetByIdAsync(recordingId, order.Id);
        if (recording is null) throw new NcsNotFoundException($"Recording {recordingId} not found");

        recording.Status = RecordingStatus.Recorded;
        recording.InstrumentNumber = req.InstrumentNumber;
        recording.BookAndPage = req.BookAndPage;
        recording.RecordedAtUtc = DateTime.UtcNow;
        recording.CscStatus = "Recorded";
        recording.UpdatedAtUtc = DateTime.UtcNow;
        orderRepo.AdvanceStatus(order, OrderStatus.RecordingConfirmed);
        await recordingRepo.SaveAsync();

        logger.LogInformation("Recording CONFIRMED for order {OrderNumber}. Instrument: {InstrumentNumber}",
            order.OrderNumber, req.InstrumentNumber);

        return new
        {
            message = "Recording confirmed. Disbursement is now authorized for Branch B/C.",
            instrumentNumber = req.InstrumentNumber,
            recordedAt = recording.RecordedAtUtc,
            closingBranch = recording.ClosingBranch.ToString()
        };
    }

    public async Task<object> RejectRecordingAsync(Guid orderId, long recordingId, RejectRecordingRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");
        var recording = await recordingRepo.GetByIdAsync(recordingId, order.Id);
        if (recording is null) throw new NcsNotFoundException($"Recording {recordingId} not found");

        recording.Status = RecordingStatus.Rejected;
        recording.CscRejectionReason = req.RejectionReason;
        recording.CscStatus = "Rejected";
        recording.UpdatedAtUtc = DateTime.UtcNow;
        await recordingRepo.SaveAsync();

        logger.LogWarning("Recording REJECTED for order {OrderNumber}. Reason: {Reason}",
            order.OrderNumber, req.RejectionReason);

        return new { message = "Recording rejected. Document must be corrected and resubmitted." };
    }

    public static ClosingBranch DetermineClosingBranch(string stateCode) =>
        stateCode?.ToUpper() switch
        {
            "NC" => ClosingBranch.BranchC_NcStatutory,
            "CA" or "WA" or "NV" or "AZ" or "ID" or "OR" or "AK" or "HI" => ClosingBranch.BranchB_EscrowState,
            _ => ClosingBranch.BranchA_NYStyle
        };

    private static string GenerateRecordingNumber() =>
        $"REC-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..6].ToUpper()}";

    private static RecordingOrderSummary ToSummary(RecordingOrder r) =>
        new(r.Id, r.RecordingNumber, r.Status.ToString(), r.ClosingBranch.ToString(),
            r.CountyName, r.StateCode, r.InstrumentNumber, r.BookAndPage,
            r.SubmittedAtUtc, r.RecordedAtUtc,
            r.CscSubmissionId, r.CscStatus, r.UccFilingRequired,
            r.ResubmissionCount, r.CreatedAtUtc);
}
