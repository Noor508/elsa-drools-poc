using OrderIntake.Api.Controllers;

namespace OrderIntake.Api.Services;

public interface IPricingService
{
    Task<List<PricingQuoteSummary>> GetQuotesAsync(Guid orderId);
    Task<PricingQuoteDetail> GetQuoteAsync(Guid orderId, long quoteId);
    Task<PricingQuoteSummary> CreateQuoteAsync(Guid orderId, CreatePricingQuoteRequest req);
    Task<object> ApproveQuoteAsync(Guid orderId, long quoteId);
}
