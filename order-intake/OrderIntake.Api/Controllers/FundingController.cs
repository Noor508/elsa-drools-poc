using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderIntake.Api.Services;

namespace OrderIntake.Api.Controllers;

[ApiController]
[Route("api/orders/{orderId:guid}/funding")]
[Authorize]
[Tags("Stage 12 — Funding")]
public class FundingController(IFundingService fundingService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<FundingRecordSummary>>> GetFunding(Guid orderId) =>
        Ok(await fundingService.GetFundingAsync(orderId));

    [HttpPost]
    [Authorize(Roles = "Admin,TitleOfficer,Closer,Manager")]
    public async Task<ActionResult<FundingRecordSummary>> CreateFundingRecord(
        Guid orderId, [FromBody] CreateFundingRequest req)
    {
        var record = await fundingService.CreateFundingRecordAsync(orderId, req);
        return CreatedAtAction(nameof(GetFunding), new { orderId }, record);
    }

    [HttpPost("{fundingId:long}/receive-wire")]
    [Authorize(Roles = "Admin,Closer,Manager")]
    public async Task<IActionResult> ReceiveWire(Guid orderId, long fundingId,
        [FromBody] ReceiveWireRequest req) =>
        Ok(await fundingService.ReceiveWireAsync(orderId, fundingId, req));

    [HttpPost("{fundingId:long}/confirm-good-funds")]
    [Authorize(Roles = "Admin,Closer,Manager")]
    public async Task<IActionResult> ConfirmGoodFunds(Guid orderId, long fundingId) =>
        Ok(await fundingService.ConfirmGoodFundsAsync(orderId, fundingId));
}

public record CreateFundingRequest(
    string LenderName,
    decimal? LoanAmount,
    string? LenderBankName,
    string? LenderRoutingNumber,
    string? LenderAccountNumber,
    string? WimsReferenceId,
    string? Notes);

public record ReceiveWireRequest(decimal AmountReceived, string? WimsReferenceId);

public record FundingRecordSummary(
    long Id, string FundingNumber, string Status, string? LenderName,
    decimal? LoanAmount, decimal? AmountReceived, bool GoodFundsConfirmed,
    DateTime? ReceivedAt, DateTime? GoodFundsConfirmedAt,
    string? WimsReferenceId, DateTime CreatedAt);
