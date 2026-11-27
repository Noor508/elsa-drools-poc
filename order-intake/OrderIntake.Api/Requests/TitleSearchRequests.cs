using OrderIntake.Api.Models;

namespace OrderIntake.Api.Requests;

public record CreateTitleSearchRequest(SearchType SearchType, string? SearchProvider, string? SearchReferenceNumber, string? Notes);

public record UpdateTitleSearchStatusRequest(SearchStatus Status, string? Notes);

public record AddSearchDocumentRequest(
    string DocumentType,
    DateOnly? DocumentDate,
    string? Grantor,
    string? Grantee,
    string? RecordedBook,
    string? RecordedPage,
    string? InstrumentNumber,
    string? Notes);
