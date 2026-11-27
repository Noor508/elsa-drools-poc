using System.Text.Json.Serialization;

namespace Elsa.Extensions.NCS.Client;

// ── Requests sent to NCS API ──────────────────────────────────────────────────

/// <summary>
/// Matches NCS API's CreateOrderRequest.
/// TransactionType values: Purchase, Refinance, Construction, HELOCEquity,
///   CommercialAcquisition, Sale1031Exchange, REO
/// EstimatedClosingDate: "yyyy-MM-dd" string (e.g. "2026-12-31")
/// </summary>
public record NcsCreateOrderRequest(
    string TransactionType,
    string State,
    string? ZipCode = null,
    decimal? PurchasePrice = null,
    string? EstimatedClosingDate = null,
    string? Notes = null);

/// <summary>
/// Matches NCS API's UpdateOrderRequest.
/// </summary>
public record NcsUpdateOrderRequest(
    string? State = null,
    string? ZipCode = null,
    decimal? PurchasePrice = null,
    string? EstimatedClosingDate = null,
    string? Notes = null);

/// <summary>
/// Activity-level party input (friendly combined form).
/// The NcsApiClient handles the two-step API call internally:
///   1. POST /api/parties  (create the party record)
///   2. POST /api/orders/{id}/parties  (link the party to the order)
///
/// PartyType values: Individual, Company, LawFirm, Bank, TitleCompany
/// Role values: Buyer, Seller, Lender, SettlementAgent, BorrowingEntity, TitleOfficer
/// </summary>
public record NcsAddPartyInput(
    string PartyName,
    string Role,
    string PartyType = "Individual",
    string? Email = null,
    string? Phone = null,
    bool IsPrimary = false,
    string? AddressLine1 = null,
    string? City = null,
    string? State = null,
    string? ZipCode = null);

/// <summary>
/// Matches NCS API's CreatePropertyRequest.
/// PropertyType values: Commercial, Industrial, Office, Retail, MultiFamily, Land, Mixed
/// </summary>
public record NcsAddPropertyRequest(
    string? AddressLine1 = null,
    string? City = null,
    string? State = null,
    string? ZipCode = null,
    string? ParcelNumber = null,
    string? PropertyType = null,
    string? LegalDescription = null);

/// <summary>
/// Matches NCS API's CreateLoanRequest (all fields optional for POC).
/// LoanType values: Conventional, FHA, VA, Commercial, Bridge, Construction
/// LienPosition values: First, Second, Third
/// </summary>
public record NcsAddLoanRequest(
    decimal? LoanAmount = null,
    string? LoanType = null,
    string? LienPosition = null,
    string? LoanNumber = null,
    long? LenderPartyId = null);

// ── Internal API response types (match actual API shape) ─────────────────────

internal record NcsOrderApiResponse(
    Guid PublicId,
    string OrderNumber,
    string TransactionType,
    string? State,
    decimal? PurchasePrice,
    string Status,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

internal record NcsPartyApiResponse(
    Guid PublicId,
    string PartyName,
    string PartyType,
    string? Email,
    string? Phone);

internal record NcsTokenApiResponse(
    string AccessToken,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt,
    Guid UserId,
    string Username,
    string FullName,
    string[] Roles);

// ── Activity-visible response types ──────────────────────────────────────────

/// <summary>
/// Order summary returned by CreateOrder and UpdateOrder activities.
/// Has BOTH "id" (string Guid) and "publicId" so existing workflow JavaScript
/// expressions (order.id and order.publicId) both work.
/// </summary>
public class NcsOrderSummary
{
    /// <summary>Guid string — same as PublicId. Named "id" for workflow JS compatibility (order.id).</summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>Guid string. Use in activity OrderId inputs for subsequent calls.</summary>
    public string PublicId { get; init; } = string.Empty;

    public string OrderNumber { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string? TransactionType { get; init; }
    public decimal? PurchasePrice { get; init; }
    public string? State { get; init; }
    public DateTime CreatedAt { get; init; }
}

/// <summary>
/// Party record returned by AddParty (from the party creation step).
/// </summary>
public record NcsPartyResponse(
    string PublicId,
    string PartyName,
    string PartyType,
    string? Email,
    string? Phone);
