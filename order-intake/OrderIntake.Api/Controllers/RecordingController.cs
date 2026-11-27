using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderIntake.Api.Models;
using OrderIntake.Api.Services;

namespace OrderIntake.Api.Controllers;

[ApiController]
[Route("api/orders/{orderId:guid}/recording")]
[Authorize]
[Tags("Stage 13 — Recording")]
public class RecordingController(IRecordingService recordingService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<RecordingOrderSummary>>> GetRecordings(Guid orderId) =>
        Ok(await recordingService.GetRecordingsAsync(orderId));

    [HttpPost]
    [Authorize(Roles = "Admin,TitleOfficer,Closer,Manager")]
    public async Task<ActionResult<RecordingOrderSummary>> SubmitRecording(
        Guid orderId, [FromBody] SubmitRecordingRequest req)
    {
        var recording = await recordingService.SubmitRecordingAsync(orderId, req);
        return CreatedAtAction(nameof(GetRecordings), new { orderId }, recording);
    }

    [HttpPost("{recordingId:long}/confirm")]
    [Authorize(Roles = "Admin,TitleOfficer,Closer,Manager")]
    public async Task<IActionResult> ConfirmRecording(Guid orderId, long recordingId,
        [FromBody] ConfirmRecordingRequest req) =>
        Ok(await recordingService.ConfirmRecordingAsync(orderId, recordingId, req));

    [HttpPost("{recordingId:long}/reject")]
    [Authorize(Roles = "Admin,TitleOfficer,Manager")]
    public async Task<IActionResult> RejectRecording(Guid orderId, long recordingId,
        [FromBody] RejectRecordingRequest req) =>
        Ok(await recordingService.RejectRecordingAsync(orderId, recordingId, req));
}

public record SubmitRecordingRequest(
    string? CountyName,
    string? StateCode,
    ClosingBranch? ClosingBranch,
    string? CscSubmissionId,
    bool UccFilingRequired = false,
    string? Notes = null);

public record ConfirmRecordingRequest(string? InstrumentNumber, string? BookAndPage);

public record RejectRecordingRequest(string RejectionReason);

public record RecordingOrderSummary(
    long Id, string RecordingNumber, string Status, string ClosingBranch,
    string? CountyName, string? StateCode, string? InstrumentNumber, string? BookAndPage,
    DateTime? SubmittedAt, DateTime? RecordedAt,
    string? CscSubmissionId, string? CscStatus, bool UccFilingRequired,
    int ResubmissionCount, DateTime CreatedAt);
