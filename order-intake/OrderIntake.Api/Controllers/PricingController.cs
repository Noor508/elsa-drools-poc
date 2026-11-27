using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderIntake.Api.Services;

namespace OrderIntake.Api.Controllers;

[ApiController]
[Route("api/orders/{orderId:guid}/pricing")]
[Authorize]
[Tags("Stage 8 — Pricing")]
public class PricingController(IPricingService pricingService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<PricingQuoteSummary>>> GetQuotes(Guid orderId) =>
        Ok(await pricingService.GetQuotesAsync(orderId));

    [HttpGet("{quoteId:long}")]
    public async Task<ActionResult<PricingQuoteDetail>> GetQuote(Guid orderId, long quoteId) =>
        Ok(await pricingService.GetQuoteAsync(orderId, quoteId));

    [HttpPost]
    [Authorize(Roles = "Admin,TitleOfficer,Manager")]
    public async Task<ActionResult<PricingQuoteSummary>> CreateQuote(Guid orderId, [FromBody] CreatePricingQuoteRequest req)
    {
        var quote = await pricingService.CreateQuoteAsync(orderId, req);
        return CreatedAtAction(nameof(GetQuote), new { orderId, quoteId = quote.Id }, quote);
    }

    [HttpPost("{quoteId:long}/approve")]
    [Authorize(Roles = "Admin,Manager,Underwriter")]
    public async Task<IActionResult> ApproveQuote(Guid orderId, long quoteId) =>
        Ok(await pricingService.ApproveQuoteAsync(orderId, quoteId));
}

public record CreatePricingQuoteRequest(
    decimal? OwnersPremium,
    decimal? LendersPremium,
    decimal? SimultaneousIssueDiscount,
    decimal? TitleSearchFee,
    decimal? ExaminationFee,
    decimal? ClosingFee,
    decimal? SettlementFee,
    decimal? RecordingFees,
    decimal? TransferTaxes,
    decimal? EndorsementFees,
    decimal? WireTransferFee,
    decimal? CourierFee,
    string? Notes,
    string? PremiumSource);

public record PricingQuoteSummary(
    long Id, string QuoteNumber, string Status, decimal TotalAmount,
    string PremiumSource,
    decimal? OwnersPremium, decimal? LendersPremium, decimal? SimultaneousIssueDiscount,
    decimal? TitleSearchFee, decimal? ExaminationFee, decimal? ClosingFee, decimal? SettlementFee,
    decimal? RecordingFees, decimal? TransferTaxes, decimal? EndorsementFees,
    decimal? WireTransferFee, string? Notes,
    DateTime CreatedAt, DateTime? ApprovedAt);

public record PricingQuoteDetail(
    long Id, string QuoteNumber, string Status, decimal TotalAmount, string PremiumSource,
    decimal? OwnersPremium, decimal? LendersPremium, decimal? SimultaneousIssueDiscount,
    decimal? TitleSearchFee, decimal? ExaminationFee, decimal? ClosingFee, decimal? SettlementFee,
    decimal? RecordingFees, decimal? TransferTaxes, decimal? EndorsementFees,
    decimal? WireTransferFee, decimal? CourierFee, string? Notes,
    List<PricingFeeItemResponse> FeeItems, DateTime CreatedAt, DateTime? ApprovedAt);

public record PricingFeeItemResponse(
    long Id, string FeeCode, string FeeDescription, string Category, decimal Amount, bool IsPaidByBuyer);
