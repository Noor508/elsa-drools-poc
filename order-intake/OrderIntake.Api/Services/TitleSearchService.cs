using OrderIntake.Api.Middleware;
using OrderIntake.Api.Models;
using OrderIntake.Api.Repositories;
using OrderIntake.Api.Requests;

namespace OrderIntake.Api.Services;

public class TitleSearchService(ITitleSearchRepository searchRepo, IOrderRepository orderRepo) : ITitleSearchService
{
    public async Task<List<object>> GetAllAsync(Guid orderId)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException("Order not found");
        var searches = await searchRepo.GetByOrderAsync(order.Id);
        return searches.Select(s => (object)ToResponse(s)).ToList();
    }

    public async Task<object> CreateAsync(Guid orderId, CreateTitleSearchRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException("Order not found");

        var search = new TitleSearch
        {
            OrderId = order.Id,
            SearchType = req.SearchType,
            SearchProvider = req.SearchProvider,
            SearchReferenceNumber = req.SearchReferenceNumber,
            Notes = req.Notes,
            Status = SearchStatus.Ordered
        };

        await searchRepo.AddAsync(search);
        orderRepo.AdvanceStatus(order, OrderStatus.TitleSearchOrdered);
        order.UpdatedAtUtc = DateTime.UtcNow;
        await searchRepo.SaveAsync();
        return ToResponse(search);
    }

    public async Task<object> UpdateStatusAsync(Guid orderId, long searchId, UpdateTitleSearchStatusRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException("Order not found");

        var search = await searchRepo.GetByIdAsync(searchId, order.Id);
        if (search is null) throw new NcsNotFoundException("Title search not found");

        search.Status = req.Status;
        if (req.Notes is not null) search.Notes = req.Notes;
        if (req.Status == SearchStatus.Received) search.ReceivedAtUtc = DateTime.UtcNow;
        if (req.Status == SearchStatus.Complete) search.CompletedAtUtc = DateTime.UtcNow;

        var allComplete = await searchRepo.AllCompleteAsync(order.Id, searchId, req.Status);
        if (allComplete) orderRepo.AdvanceStatus(order, OrderStatus.TitleSearchComplete);

        order.UpdatedAtUtc = DateTime.UtcNow;
        await searchRepo.SaveAsync();
        return ToResponse(search);
    }

    public async Task<object> AddDocumentAsync(Guid orderId, long searchId, AddSearchDocumentRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException("Order not found");

        var search = await searchRepo.GetByIdAsync(searchId, order.Id);
        if (search is null) throw new NcsNotFoundException("Title search not found");

        var doc = new SearchDocument
        {
            TitleSearchId = search.Id,
            DocumentType = req.DocumentType,
            DocumentDate = req.DocumentDate,
            Grantor = req.Grantor,
            Grantee = req.Grantee,
            RecordedBook = req.RecordedBook,
            RecordedPage = req.RecordedPage,
            InstrumentNumber = req.InstrumentNumber,
            Notes = req.Notes
        };

        await searchRepo.AddDocumentAsync(doc);
        await searchRepo.SaveAsync();
        return ToDocResponse(doc);
    }

    public async Task<List<object>> GetDocumentsAsync(Guid orderId, long searchId)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException("Order not found");
        var docs = await searchRepo.GetDocumentsAsync(searchId);
        return docs.Select(d => (object)ToDocResponse(d)).ToList();
    }

    private static object ToResponse(TitleSearch s) => new
    {
        s.Id,
        SearchType = s.SearchType.ToString(),
        Status = s.Status.ToString(),
        s.SearchProvider,
        s.SearchReferenceNumber,
        s.Notes,
        s.OrderedAtUtc,
        s.ReceivedAtUtc,
        s.CompletedAtUtc,
        DocumentCount = s.Documents.Count,
        Documents = s.Documents.Select(ToDocResponse)
    };

    private static object ToDocResponse(SearchDocument d) => new
    {
        d.Id, d.DocumentType, d.DocumentDate, d.Grantor, d.Grantee,
        d.RecordedBook, d.RecordedPage, d.InstrumentNumber, d.Notes
    };
}
