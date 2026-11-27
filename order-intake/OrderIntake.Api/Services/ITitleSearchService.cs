using OrderIntake.Api.Requests;

namespace OrderIntake.Api.Services;

public interface ITitleSearchService
{
    Task<List<object>> GetAllAsync(Guid orderId);
    Task<object> CreateAsync(Guid orderId, CreateTitleSearchRequest req);
    Task<object> UpdateStatusAsync(Guid orderId, long searchId, UpdateTitleSearchStatusRequest req);
    Task<object> AddDocumentAsync(Guid orderId, long searchId, AddSearchDocumentRequest req);
    Task<List<object>> GetDocumentsAsync(Guid orderId, long searchId);
}
