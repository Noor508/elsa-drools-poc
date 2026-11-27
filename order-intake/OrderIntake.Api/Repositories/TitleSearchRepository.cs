using Microsoft.EntityFrameworkCore;
using OrderIntake.Api.Data;
using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public class TitleSearchRepository(AppDbContext db) : ITitleSearchRepository
{
    public Task<List<TitleSearch>> GetByOrderAsync(long orderId) =>
        db.TitleSearches.Include(s => s.Documents).Where(s => s.OrderId == orderId).ToListAsync();

    public Task<TitleSearch?> GetByIdAsync(long searchId, long orderId) =>
        db.TitleSearches.FirstOrDefaultAsync(s => s.Id == searchId && s.OrderId == orderId);

    public Task<bool> AllCompleteAsync(long orderId, long updatedSearchId, SearchStatus updatedStatus) =>
        db.TitleSearches.Where(s => s.OrderId == orderId)
            .AllAsync(s => s.Id == updatedSearchId ? updatedStatus == SearchStatus.Complete : s.Status == SearchStatus.Complete);

    public async Task AddAsync(TitleSearch search) => await db.TitleSearches.AddAsync(search);

    public async Task AddDocumentAsync(SearchDocument document) => await db.SearchDocuments.AddAsync(document);

    public Task<List<SearchDocument>> GetDocumentsAsync(long searchId) =>
        db.SearchDocuments.Where(d => d.TitleSearchId == searchId).ToListAsync();

    public Task SaveAsync() => db.SaveChangesAsync();
}
