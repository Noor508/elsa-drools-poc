using OrderIntake.Api.Controllers;
using OrderIntake.Api.Middleware;
using OrderIntake.Api.Models;
using OrderIntake.Api.Repositories;

namespace OrderIntake.Api.Services;

public class PricingService(IPricingRepository pricingRepo, IOrderRepository orderRepo, ILogger<PricingService> logger) : IPricingService
{
    public async Task<List<PricingQuoteSummary>> GetQuotesAsync(Guid orderId)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");
        var quotes = await pricingRepo.GetByOrderAsync(order.Id);
        return quotes.Select(ToSummary).ToList();
    }

    public async Task<PricingQuoteDetail> GetQuoteAsync(Guid orderId, long quoteId)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");
        var quote = await pricingRepo.GetByIdAsync(quoteId, order.Id);
        if (quote is null) throw new NcsNotFoundException($"Quote {quoteId} not found");
        return ToDetail(quote);
    }

    public async Task<PricingQuoteSummary> CreateQuoteAsync(Guid orderId, CreatePricingQuoteRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");

        var quote = new PricingQuote
        {
            OrderId = order.Id,
            QuoteNumber = GenerateQuoteNumber(),
            Status = PricingStatus.Draft,
            OwnersPremium = req.OwnersPremium,
            LendersPremium = req.LendersPremium,
            SimultaneousIssueDiscount = req.SimultaneousIssueDiscount,
            TitleSearchFee = req.TitleSearchFee,
            ExaminationFee = req.ExaminationFee,
            ClosingFee = req.ClosingFee,
            SettlementFee = req.SettlementFee,
            RecordingFees = req.RecordingFees,
            TransferTaxes = req.TransferTaxes,
            EndorsementFees = req.EndorsementFees,
            WireTransferFee = req.WireTransferFee,
            CourierFee = req.CourierFee,
            Notes = req.Notes,
            PremiumSource = req.PremiumSource ?? "Manual"
        };
        quote.TotalAmount = ComputeTotal(quote);

        await pricingRepo.AddAsync(quote);
        orderRepo.AdvanceStatus(order, OrderStatus.PricingDraft);
        await pricingRepo.SaveAsync();
        logger.LogInformation("Pricing quote {QuoteNumber} created for order {OrderNumber}", quote.QuoteNumber, order.OrderNumber);
        return ToSummary(quote);
    }

    public async Task<object> ApproveQuoteAsync(Guid orderId, long quoteId)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");
        var quote = await pricingRepo.GetByIdAsync(quoteId, order.Id);
        if (quote is null) throw new NcsNotFoundException($"Quote {quoteId} not found");
        if (quote.Status == PricingStatus.Approved) throw new NcsValidationException("Quote is already approved");

        quote.Status = PricingStatus.Approved;
        quote.ApprovedAtUtc = DateTime.UtcNow;
        quote.UpdatedAtUtc = DateTime.UtcNow;
        orderRepo.AdvanceStatus(order, OrderStatus.PricingApproved);
        await pricingRepo.SaveAsync();
        logger.LogInformation("Pricing quote {QuoteNumber} approved for order {OrderNumber}", quote.QuoteNumber, order.OrderNumber);
        return new { message = "Quote approved", quoteNumber = quote.QuoteNumber };
    }

    private static decimal ComputeTotal(PricingQuote q) =>
        (q.OwnersPremium ?? 0) + (q.LendersPremium ?? 0)
        - (q.SimultaneousIssueDiscount ?? 0)
        + (q.TitleSearchFee ?? 0) + (q.ExaminationFee ?? 0)
        + (q.ClosingFee ?? 0) + (q.SettlementFee ?? 0)
        + (q.RecordingFees ?? 0) + (q.TransferTaxes ?? 0)
        + (q.EndorsementFees ?? 0) + (q.WireTransferFee ?? 0)
        + (q.CourierFee ?? 0);

    private static string GenerateQuoteNumber() =>
        $"QT-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..6].ToUpper()}";

    private static PricingQuoteSummary ToSummary(PricingQuote q) =>
        new(q.Id, q.QuoteNumber, q.Status.ToString(), q.TotalAmount, q.PremiumSource,
            q.OwnersPremium, q.LendersPremium, q.SimultaneousIssueDiscount,
            q.TitleSearchFee, q.ExaminationFee, q.ClosingFee, q.SettlementFee,
            q.RecordingFees, q.TransferTaxes, q.EndorsementFees,
            q.WireTransferFee, q.Notes, q.CreatedAtUtc, q.ApprovedAtUtc);

    private static PricingQuoteDetail ToDetail(PricingQuote q) =>
        new(q.Id, q.QuoteNumber, q.Status.ToString(), q.TotalAmount, q.PremiumSource,
            q.OwnersPremium, q.LendersPremium, q.SimultaneousIssueDiscount,
            q.TitleSearchFee, q.ExaminationFee, q.ClosingFee, q.SettlementFee,
            q.RecordingFees, q.TransferTaxes, q.EndorsementFees,
            q.WireTransferFee, q.CourierFee, q.Notes,
            q.FeeItems.Select(f => new PricingFeeItemResponse(f.Id, f.FeeCode, f.FeeDescription, f.Category.ToString(), f.Amount, f.IsPaidByBuyer)).ToList(),
            q.CreatedAtUtc, q.ApprovedAtUtc);
}
