using OrderIntake.Api.Controllers;

namespace OrderIntake.Api.Services;

public interface IDocumentExchangeService
{
    Task<List<DocumentPackageSummary>> GetPackagesAsync(Guid orderId);
    Task<DocumentPackageSummary> CreatePackageAsync(Guid orderId, CreateDocumentPackageRequest req);
    Task<object> SendPackageAsync(Guid orderId, long packageId);
    Task<object> AcknowledgeAsync(Guid orderId, long packageId);
}
