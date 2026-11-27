using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public interface ITitleSearchRepository
{
    Task<List<TitleSearch>> GetByOrderAsync(long orderId);
    Task<TitleSearch?> GetByIdAsync(long searchId, long orderId);
    Task<bool> AllCompleteAsync(long orderId, long updatedSearchId, SearchStatus updatedStatus);
    Task AddAsync(TitleSearch search);
    Task AddDocumentAsync(SearchDocument document);
    Task<List<SearchDocument>> GetDocumentsAsync(long searchId);
    Task SaveAsync();
}
