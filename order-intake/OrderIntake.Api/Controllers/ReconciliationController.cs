using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderIntake.Api.Services;

namespace OrderIntake.Api.Controllers;

[ApiController]
[Route("api/orders/{orderId:guid}/reconciliation")]
[Authorize]
[Tags("Stage 18 — Reconciliation & Closure")]
public class ReconciliationController(IReconciliationService reconciliationService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<FileReconciliationResponse>> GetReconciliation(Guid orderId)
    {
        var rec = await reconciliationService.GetReconciliationAsync(orderId);
        if (rec is null) return NotFound(new { message = "No reconciliation record found for this order" });
        return Ok(rec);
    }

    [HttpPost("start")]
    [Authorize(Roles = "Admin,Manager,Closer")]
    public async Task<ActionResult<FileReconciliationResponse>> StartReconciliation(Guid orderId)
    {
        var rec = await reconciliationService.StartReconciliationAsync(orderId);
        return CreatedAtAction(nameof(GetReconciliation), new { orderId }, rec);
    }

    [HttpPost("close")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> CloseFile(Guid orderId, [FromBody] CloseFileRequest req) =>
        Ok(await reconciliationService.CloseFileAsync(orderId, req));

    [HttpGet("readiness")]
    public async Task<ActionResult<ClosureReadinessResponse>> GetClosureReadiness(Guid orderId) =>
        Ok(await reconciliationService.GetClosureReadinessAsync(orderId));
}

public record CloseFileRequest(string? ClosureNotes);

public record FileReconciliationResponse(
    long Id, string ReconciliationNumber, string Status,
    bool RecordingConfirmed, bool AllDisbursementsComplete, bool SettlementBalanced,
    bool PremiumRemitted, bool PolicyIssued, bool DocumentsDelivered,
    decimal TrustAccountBalance, bool TrustAccountClear,
    int RetentionYears, DateOnly? RetentionExpiresOn,
    DateTime? ClosedAt, string? ClosureNotes, DateTime CreatedAt);

public record ReadinessItem(string Stage, bool IsComplete, string Detail);

public record ClosureReadinessResponse(
    string OrderNumber, string OrderStatus, bool ReadyToClose,
    int CompletedStages, int TotalStages, List<ReadinessItem> Items);
