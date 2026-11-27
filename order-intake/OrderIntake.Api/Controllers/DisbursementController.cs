using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderIntake.Api.Models;
using OrderIntake.Api.Services;

namespace OrderIntake.Api.Controllers;

[ApiController]
[Route("api/orders/{orderId:guid}/disbursement")]
[Authorize]
[Tags("Stage 14 — Disbursement")]
public class DisbursementController(IDisbursementService disbursementService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<DisbursementSummary>>> GetDisbursements(Guid orderId) =>
        Ok(await disbursementService.GetDisbursementsAsync(orderId));

    [HttpPost]
    [Authorize(Roles = "Admin,Closer,Manager")]
    public async Task<ActionResult<DisbursementSummary>> CreateDisbursement(
        Guid orderId, [FromBody] CreateDisbursementRequest req)
    {
        var record = await disbursementService.CreateDisbursementAsync(orderId, req);
        return CreatedAtAction(nameof(GetDisbursements), new { orderId }, record);
    }


    [HttpPost("{disbursementId:long}/authorize")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> Authorize(Guid orderId, long disbursementId) =>
        Ok(await disbursementService.AuthorizeAsync(orderId, disbursementId));

    [HttpPost("{disbursementId:long}/complete")]
    [Authorize(Roles = "Admin,Closer,Manager")]
    public async Task<IActionResult> Complete(Guid orderId, long disbursementId,
        [FromBody] CompleteDisbursementRequest req) =>
        Ok(await disbursementService.CompleteAsync(orderId, disbursementId, req));
}

public record CreateDisbursementRequest(
    string PayeeName,
    DisbursementPayeeType PayeeType,
    decimal Amount,
    DisbursementMethod Method,
    string? BankName,
    string? RoutingNumber,
    string? AccountNumber,
    string? Notes);

public record CompleteDisbursementRequest(string? WimsOutgoingId);

public record DisbursementSummary(
    long Id, string DisbursementNumber, string Status, string PayeeName,
    string PayeeType, decimal Amount, string Method,
    DateTime? AuthorizedAt, DateTime? DisbursedAt, string? WimsOutgoingId, DateTime CreatedAt);
