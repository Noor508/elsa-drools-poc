using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderIntake.Api.Services;

namespace OrderIntake.Api.Controllers;

[ApiController]
[Route("api/orders/{orderId:guid}/settlement")]
[Authorize]
[Tags("Stage 15 — Settlement")]
public class SettlementController(ISettlementService settlementService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<SettlementStatementResponse>> GetStatement(Guid orderId)
    {
        var stmt = await settlementService.GetStatementAsync(orderId);
        if (stmt is null) return NotFound(new { message = "No settlement statement found for this order" });
        return Ok(stmt);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Closer,Manager")]
    public async Task<ActionResult<SettlementStatementResponse>> CreateStatement(
        Guid orderId, [FromBody] CreateSettlementRequest req)
    {
        var stmt = await settlementService.CreateStatementAsync(orderId, req);
        return CreatedAtAction(nameof(GetStatement), new { orderId }, stmt);
    }

    [HttpPost("reconcile")]
    [Authorize(Roles = "Admin,Manager,Closer")]
    public async Task<IActionResult> Reconcile(Guid orderId, [FromBody] ReconcileRequest req) =>
        Ok(await settlementService.ReconcileAsync(orderId, req));
}

public record CreateSettlementRequest(
    decimal PurchasePrice, decimal LoanProceeds, decimal EarnestMoneyDeposit,
    decimal SellerCredits, decimal OtherCredits,
    decimal PayoffToExistingLender, decimal NetProceedsToSeller,
    decimal TitleInsurancePremium, decimal RecordingFees, decimal TransferTaxes,
    decimal ClosingCosts, decimal OtherDisbursements);

public record ReconcileRequest(bool TitleSystemReconciled, bool EscrowLedgerReconciled, bool LenderCdReconciled);

public record SettlementStatementResponse(
    long Id, string StatementNumber, string Status,
    decimal PurchasePrice, decimal LoanProceeds, decimal EarnestMoneyDeposit,
    decimal SellerCredits, decimal OtherCredits, decimal TotalSources,
    decimal PayoffToExistingLender, decimal NetProceedsToSeller,
    decimal TitleInsurancePremium, decimal RecordingFees, decimal TransferTaxes,
    decimal ClosingCosts, decimal OtherDisbursements, decimal TotalUses,
    decimal BalanceDifference, bool IsBalanced,
    bool TitleSystemReconciled, bool EscrowLedgerReconciled, bool LenderCdReconciled,
    bool ThreeWayReconciliationComplete, DateTime? ReconciledAt, DateTime CreatedAt);
