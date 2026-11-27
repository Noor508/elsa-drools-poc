using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;

namespace Elsa.Extensions.NCS.Client;

/// <summary>
/// Typed wrapper for the NCS TitleFlow REST API.
///
/// AUTHENTICATION: Automatically logs in as the configured admin user and caches
/// the JWT token for 55 minutes (the token lasts 60 minutes). Configure via:
///   NCS:AdminUser     (default: admin)
///   NCS:AdminPassword (default: Demo1234!)
///
/// ALL METHODS throw HttpRequestException on non-2xx responses.
///
/// AddPartyAsync is a 2-step operation:
///   1. POST /api/parties           → creates the party record
///   2. POST /api/orders/{id}/parties → links the party to the order
/// </summary>
public class NcsApiClient(IHttpClientFactory httpClientFactory, IConfiguration configuration)
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    // Static token cache — shared across all instances (singleton pattern for token).
    private static string? _cachedToken;
    private static DateTime _tokenExpiry = DateTime.MinValue;
    private static readonly SemaphoreSlim AuthLock = new(1, 1);

    private HttpClient CreateClient() => httpClientFactory.CreateClient("NCS");

    // ── Authentication ────────────────────────────────────────────────────────

    private async Task<string> GetTokenAsync(CancellationToken ct)
    {
        if (!string.IsNullOrEmpty(_cachedToken) && DateTime.UtcNow < _tokenExpiry)
            return _cachedToken!;

        await AuthLock.WaitAsync(ct);
        try
        {
            // Double-check inside lock.
            if (!string.IsNullOrEmpty(_cachedToken) && DateTime.UtcNow < _tokenExpiry)
                return _cachedToken!;

            var username = configuration["NCS:AdminUser"] ?? "admin";
            var password = configuration["NCS:AdminPassword"] ?? "Demo1234!";

            var loginPayload = new { Username = username, Password = password };
            var client = CreateClient();
            var loginResponse = await client.PostAsJsonAsync("api/auth/login", loginPayload, JsonOpts, ct);
            loginResponse.EnsureSuccessStatusCode();

            var tokenResp = await loginResponse.Content.ReadFromJsonAsync<NcsTokenApiResponse>(JsonOpts, ct)
                ?? throw new InvalidOperationException("NCS auth/login returned no token.");

            _cachedToken = tokenResp.AccessToken;
            _tokenExpiry = DateTime.UtcNow.AddMinutes(55);

            return _cachedToken;
        }
        finally
        {
            AuthLock.Release();
        }
    }

    private async Task<HttpClient> AuthenticatedClientAsync(CancellationToken ct)
    {
        var token = await GetTokenAsync(ct);
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    // ── Order operations ──────────────────────────────────────────────────────

    public async Task<NcsOrderSummary> CreateOrderAsync(NcsCreateOrderRequest req, CancellationToken ct = default)
    {
        var client = await AuthenticatedClientAsync(ct);

        // Map to API shape (EstimatedClosingDate as DateOnly string is passed through as-is)
        var apiReq = new
        {
            TransactionType = req.TransactionType,
            State = req.State,
            ZipCode = req.ZipCode,
            PurchasePrice = req.PurchasePrice,
            EstimatedClosingDate = req.EstimatedClosingDate,
            Notes = req.Notes
        };

        var response = await client.PostAsJsonAsync("api/orders", apiReq, JsonOpts, ct);
        response.EnsureSuccessStatusCode();

        var apiResp = await response.Content.ReadFromJsonAsync<NcsOrderApiResponse>(JsonOpts, ct)
            ?? throw new InvalidOperationException("NCS API returned null for CreateOrder.");

        return MapOrderSummary(apiResp);
    }

    public async Task<NcsOrderSummary> UpdateOrderAsync(string orderId, NcsUpdateOrderRequest req, CancellationToken ct = default)
    {
        var id = ParseGuid(orderId, nameof(orderId));
        var client = await AuthenticatedClientAsync(ct);

        var apiReq = new
        {
            State = req.State,
            ZipCode = req.ZipCode,
            PurchasePrice = req.PurchasePrice,
            EstimatedClosingDate = req.EstimatedClosingDate,
            Notes = req.Notes
        };

        var response = await client.PatchAsJsonAsync($"api/orders/{id}", apiReq, JsonOpts, ct);
        response.EnsureSuccessStatusCode();

        var apiResp = await response.Content.ReadFromJsonAsync<NcsOrderApiResponse>(JsonOpts, ct)
            ?? throw new InvalidOperationException($"NCS API returned null for UpdateOrder({id}).");

        return MapOrderSummary(apiResp);
    }

    public async Task<NcsOrderSummary> GetOrderAsync(string orderId, CancellationToken ct = default)
    {
        var id = ParseGuid(orderId, nameof(orderId));
        var client = await AuthenticatedClientAsync(ct);

        var response = await client.GetAsync($"api/orders/{id}", ct);
        response.EnsureSuccessStatusCode();

        var apiResp = await response.Content.ReadFromJsonAsync<NcsOrderApiResponse>(JsonOpts, ct)
            ?? throw new InvalidOperationException($"NCS API returned null for GetOrder({id}).");

        return MapOrderSummary(apiResp);
    }

    // ── Party operations (2-step: create party, then link to order) ───────────

    /// <summary>
    /// Two-step operation:
    ///   Step 1 — POST /api/parties to create the party record.
    ///   Step 2 — POST /api/orders/{orderId}/parties to link the new party to the order.
    /// Returns the created party summary.
    /// </summary>
    public async Task<NcsPartyResponse> AddPartyAsync(string orderId, NcsAddPartyInput input, CancellationToken ct = default)
    {
        var id = ParseGuid(orderId, nameof(orderId));
        var client = await AuthenticatedClientAsync(ct);

        // Step 1: Create the party.
        var createPartyReq = new
        {
            PartyName = input.PartyName,
            PartyType = input.PartyType,
            Email = input.Email,
            Phone = input.Phone,
            AddressLine1 = input.AddressLine1,
            City = input.City,
            State = input.State,
            ZipCode = input.ZipCode
        };

        var createResponse = await client.PostAsJsonAsync("api/parties", createPartyReq, JsonOpts, ct);
        createResponse.EnsureSuccessStatusCode();

        var party = await createResponse.Content.ReadFromJsonAsync<NcsPartyApiResponse>(JsonOpts, ct)
            ?? throw new InvalidOperationException("NCS API returned null when creating party.");

        // Step 2: Link the party to the order.
        var linkReq = new
        {
            PartyPublicId = party.PublicId,
            Role = input.Role,
            IsPrimary = input.IsPrimary
        };

        // Need a fresh authenticated client (previous one may have had its headers used)
        var linkClient = await AuthenticatedClientAsync(ct);
        var linkResponse = await linkClient.PostAsJsonAsync($"api/orders/{id}/parties", linkReq, JsonOpts, ct);
        linkResponse.EnsureSuccessStatusCode();

        return new NcsPartyResponse(
            PublicId: party.PublicId.ToString(),
            PartyName: party.PartyName,
            PartyType: party.PartyType,
            Email: party.Email,
            Phone: party.Phone);
    }

    // ── Property operations ───────────────────────────────────────────────────

    public async Task AddPropertyAsync(string orderId, NcsAddPropertyRequest req, CancellationToken ct = default)
    {
        var id = ParseGuid(orderId, nameof(orderId));
        var client = await AuthenticatedClientAsync(ct);

        var apiReq = new
        {
            AddressLine1 = req.AddressLine1,
            City = req.City,
            State = req.State,
            ZipCode = req.ZipCode,
            ParcelNumber = req.ParcelNumber,
            PropertyType = req.PropertyType,
            LegalDescription = req.LegalDescription
        };

        var response = await client.PostAsJsonAsync($"api/orders/{id}/properties", apiReq, JsonOpts, ct);
        response.EnsureSuccessStatusCode();
    }

    // ── Loan operations ───────────────────────────────────────────────────────

    public async Task AddLoanAsync(string orderId, NcsAddLoanRequest req, CancellationToken ct = default)
    {
        var id = ParseGuid(orderId, nameof(orderId));
        var client = await AuthenticatedClientAsync(ct);

        var apiReq = new
        {
            LenderPartyId = req.LenderPartyId,
            LoanAmount = req.LoanAmount,
            LoanType = req.LoanType,
            LienPosition = req.LienPosition,
            LoanNumber = req.LoanNumber
        };

        var response = await client.PostAsJsonAsync($"api/orders/{id}/loans", apiReq, JsonOpts, ct);
        response.EnsureSuccessStatusCode();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static NcsOrderSummary MapOrderSummary(NcsOrderApiResponse r) => new()
    {
        Id = r.PublicId.ToString(),
        PublicId = r.PublicId.ToString(),
        OrderNumber = r.OrderNumber,
        Status = r.Status,
        TransactionType = r.TransactionType,
        PurchasePrice = r.PurchasePrice,
        State = r.State,
        CreatedAt = r.CreatedAtUtc
    };

    private static Guid ParseGuid(string value, string paramName)
    {
        if (Guid.TryParse(value, out var g)) return g;
        throw new ArgumentException($"'{paramName}' is not a valid Guid: '{value}'");
    }
}
