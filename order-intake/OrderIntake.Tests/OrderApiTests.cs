using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderIntake.Api.Data;
using OrderIntake.Api.Models;
using OrderIntake.Api.Requests;
using OrderIntake.Api.Responses;

namespace OrderIntake.Tests;

public class OrderApiTests : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    private readonly HttpClient _client;
    private readonly SqliteConnection _connection;

    public OrderApiTests(WebApplicationFactory<Program> factory)
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        _client = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureServices(services =>
            {
                services.AddDbContext<AppDbContext>(opts =>
                    opts.UseSqlite(_connection));

                using var sp = services.BuildServiceProvider();
                using var scope = sp.CreateScope();
                scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
            });
        }).CreateClient();
    }

    public void Dispose() => _connection.Dispose();

    [Fact]
    public async Task CreateOrder_Returns201WithOrderNumber()
    {
        var req = new CreateOrderRequest(
            TransactionType: TransactionType.Purchase,
            State: "TX",
            ZipCode: "78701",
            PurchasePrice: 750000m,
            EstimatedClosingDate: DateOnly.FromDateTime(DateTime.Today.AddDays(30)),
            Notes: "Commercial purchase");

        var response = await _client.PostAsJsonAsync("/api/orders", req);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = await response.Content.ReadFromJsonAsync<OrderSummaryResponse>();
        Assert.NotNull(order);
        Assert.StartsWith("NCS-", order.OrderNumber);
        Assert.Equal("Opened", order.Status);
    }

    [Fact]
    public async Task GetOrders_ReturnsOk()
    {
        var response = await _client.GetAsync("/api/orders");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CreateAndGetOrder_RoundTrip()
    {
        var req = new CreateOrderRequest(
            TransactionType: TransactionType.Purchase,
            State: "CA",
            ZipCode: "90210",
            PurchasePrice: 2_500_000m,
            EstimatedClosingDate: null,
            Notes: null);

        var createResp = await _client.PostAsJsonAsync("/api/orders", req);
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);

        var created = await createResp.Content.ReadFromJsonAsync<OrderSummaryResponse>();
        Assert.NotNull(created);

        var getResp = await _client.GetAsync($"/api/orders/{created.PublicId}");
        Assert.Equal(HttpStatusCode.OK, getResp.StatusCode);

        var detail = await getResp.Content.ReadFromJsonAsync<OrderDetailResponse>();
        Assert.NotNull(detail);
        Assert.Equal(created.OrderNumber, detail.OrderNumber);
        Assert.Equal("CA", detail.State);
        Assert.Equal(2_500_000m, detail.PurchasePrice);
    }

    [Fact]
    public async Task GetOrder_NotFound_Returns404()
    {
        var response = await _client.GetAsync($"/api/orders/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CreateParty_Returns201()
    {
        var req = new CreatePartyRequest(
            PartyName: "Acme Corp",
            PartyType: PartyType.Company,
            Email: "contact@acme.com",
            Phone: "512-555-1234",
            AddressLine1: "123 Main St",
            City: "Austin",
            State: "TX",
            ZipCode: "78701");

        var response = await _client.PostAsJsonAsync("/api/parties", req);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var party = await response.Content.ReadFromJsonAsync<PartyResponse>();
        Assert.NotNull(party);
        Assert.Equal("Acme Corp", party.PartyName);
    }
}
