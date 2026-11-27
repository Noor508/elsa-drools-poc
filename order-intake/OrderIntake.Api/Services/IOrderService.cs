using OrderIntake.Api.Requests;
using OrderIntake.Api.Responses;

namespace OrderIntake.Api.Services;

public interface IOrderService
{
    Task<OrderSummaryResponse> CreateAsync(CreateOrderRequest req);
    Task<List<OrderSummaryResponse>> GetAllAsync(string? status, string? search, int page, int pageSize);
    Task<OrderDetailResponse?> GetByIdAsync(Guid id);
    Task<OrderSummaryResponse?> UpdateAsync(Guid id, UpdateOrderRequest req);
    Task<bool> AddPartyAsync(Guid id, AddOrderPartyRequest req);
    Task<bool> RemovePartyAsync(Guid id, long partyId);
    Task AddPropertyAsync(Guid id, CreatePropertyRequest req);
    Task<List<OrderPropertyResponse>> GetPropertiesAsync(Guid id);
    Task AddLoanAsync(Guid id, CreateLoanRequest req);
    Task<List<OrderLoanResponse>> GetLoansAsync(Guid id);
    Task<OrderSummaryResponse> IntakeAsync(OrderIntakeRequest req);
}
