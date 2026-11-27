using OrderIntake.Api.Models;
using OrderIntake.Api.Repositories;
using OrderIntake.Api.Requests;
using OrderIntake.Api.Responses;

namespace OrderIntake.Api.Services;

public class OrderService(IOrderRepository orderRepo) : IOrderService
{
    public async Task<OrderSummaryResponse> CreateAsync(CreateOrderRequest req)
    {
        var order = new Order
        {
            OrderNumber = GenerateOrderNumber(),
            TransactionType = req.TransactionType,
            State = req.State,
            ZipCode = req.ZipCode,
            PurchasePrice = req.PurchasePrice,
            EstimatedClosingDate = req.EstimatedClosingDate,
            Notes = req.Notes,
            Status = OrderStatus.Opened
        };
        order.StatusHistory.Add(new OrderStatusHistory { Status = OrderStatus.Opened, Reason = "Order created" });
        orderRepo.AddOrder(order);
        await orderRepo.SaveAsync();
        return ToSummary(order);
    }

    public async Task<List<OrderSummaryResponse>> GetAllAsync(string? status, string? search, int page, int pageSize)
    {
        var orders = await orderRepo.ListAsync(status, search, page, pageSize);
        return orders.Select(ToSummary).ToList();
    }

    public async Task<OrderDetailResponse?> GetByIdAsync(Guid id)
    {
        var order = await orderRepo.FindWithDetailsAsync(id);
        return order is null ? null : ToDetail(order);
    }

    public async Task<OrderSummaryResponse?> UpdateAsync(Guid id, UpdateOrderRequest req)
    {
        var order = await orderRepo.FindAsync(id);
        if (order is null) return null;
        if (req.State is not null) order.State = req.State;
        if (req.ZipCode is not null) order.ZipCode = req.ZipCode;
        if (req.PurchasePrice is not null) order.PurchasePrice = req.PurchasePrice;
        if (req.EstimatedClosingDate is not null) order.EstimatedClosingDate = req.EstimatedClosingDate;
        if (req.Notes is not null) order.Notes = req.Notes;
        order.UpdatedAtUtc = DateTime.UtcNow;
        await orderRepo.SaveAsync();
        return ToSummary(order);
    }

    public async Task<bool> AddPartyAsync(Guid id, AddOrderPartyRequest req)
    {
        var order = await orderRepo.FindWithPartiesAsync(id);
        if (order is null) return false;

        var party = await orderRepo.FindPartyByPublicIdAsync(req.PartyPublicId);
        if (party is null) return false;

        if (order.OrderParties.Any(op => op.PartyId == party.Id && op.Role == req.Role && op.IsActive))
            throw new InvalidOperationException("Party already linked with this role");

        order.OrderParties.Add(new OrderParty { PartyId = party.Id, Role = req.Role, IsPrimary = req.IsPrimary });
        orderRepo.AdvanceStatus(order, OrderStatus.PartiesAdded);
        order.UpdatedAtUtc = DateTime.UtcNow;
        await orderRepo.SaveAsync();
        return true;
    }

    public async Task<bool> RemovePartyAsync(Guid id, long partyId)
    {
        var op = await orderRepo.FindOrderPartyAsync(id, partyId);
        if (op is null) return false;
        op.IsActive = false;
        op.Order.UpdatedAtUtc = DateTime.UtcNow;
        await orderRepo.SaveAsync();
        return true;
    }

    public async Task AddPropertyAsync(Guid id, CreatePropertyRequest req)
    {
        var order = await orderRepo.FindWithPropertiesAsync(id);
        if (order is null) throw new KeyNotFoundException("Order not found");

        var property = new Property
        {
            AddressLine1 = req.AddressLine1,
            City = req.City,
            State = req.State,
            ZipCode = req.ZipCode,
            ParcelNumber = req.ParcelNumber,
            PropertyType = req.PropertyType,
            LegalDescription = req.LegalDescription
        };
        orderRepo.AddProperty(property);

        var seq = order.OrderProperties.Count + 1;
        order.OrderProperties.Add(new OrderProperty { Property = property, IsPrimary = seq == 1, SequenceNo = seq });
        orderRepo.AdvanceStatus(order, OrderStatus.PropertyAdded);
        order.UpdatedAtUtc = DateTime.UtcNow;
        await orderRepo.SaveAsync();
    }

    public async Task<List<OrderPropertyResponse>> GetPropertiesAsync(Guid id)
    {
        var order = await orderRepo.FindWithPropertiesAsync(id);
        if (order is null) throw new KeyNotFoundException("Order not found");
        return order.OrderProperties.Select(op => new OrderPropertyResponse(
            op.Id, op.PropertyId,
            op.Property.AddressLine1, op.Property.City, op.Property.State, op.Property.ZipCode,
            op.Property.ParcelNumber, op.Property.PropertyType?.ToString(), op.IsPrimary)).ToList();
    }

    public async Task AddLoanAsync(Guid id, CreateLoanRequest req)
    {
        var order = await orderRepo.FindWithLoansAsync(id);
        if (order is null) throw new KeyNotFoundException("Order not found");

        var seq = order.OrderLoans.Count + 1;
        order.OrderLoans.Add(new OrderLoan
        {
            LenderPartyId = req.LenderPartyId,
            LoanAmount = req.LoanAmount,
            LoanType = req.LoanType,
            LienPosition = req.LienPosition,
            LoanNumber = req.LoanNumber,
            LoanSequence = seq
        });

        if (order.Status == OrderStatus.PropertyAdded)
            orderRepo.AdvanceStatus(order, OrderStatus.ReadyForTitleSearch);
        order.UpdatedAtUtc = DateTime.UtcNow;
        await orderRepo.SaveAsync();
    }

    public async Task<List<OrderLoanResponse>> GetLoansAsync(Guid id)
    {
        var order = await orderRepo.FindWithLoansAsync(id);
        if (order is null) throw new KeyNotFoundException("Order not found");
        return order.OrderLoans.Select(l => new OrderLoanResponse(
            l.Id, l.LoanSequence, l.LenderParty?.PartyName,
            l.LoanAmount, l.LoanType?.ToString(), l.LienPosition?.ToString(), l.LoanNumber)).ToList();
    }

    public async Task<OrderSummaryResponse> IntakeAsync(OrderIntakeRequest req)
    {
        var tx = await orderRepo.BeginTransactionAsync();
        try
        {
            var order = new Order
            {
                OrderNumber = GenerateOrderNumber(),
                TransactionType = req.Order.TransactionType,
                State = req.Order.State,
                ZipCode = req.Order.ZipCode,
                PurchasePrice = req.Order.PurchasePrice,
                EstimatedClosingDate = req.Order.EstimatedClosingDate,
                Notes = req.Order.Notes,
                Status = OrderStatus.Opened
            };
            order.StatusHistory.Add(new OrderStatusHistory { Status = OrderStatus.Opened, Reason = "Order created" });
            orderRepo.AddOrder(order);
            await orderRepo.SaveAsync();

            if (req.Property is { } p && (p.AddressLine1 != null || p.City != null || p.ParcelNumber != null))
            {
                var property = new Property
                {
                    AddressLine1 = p.AddressLine1, City = p.City, State = p.State,
                    ZipCode = p.ZipCode, PropertyType = p.PropertyType,
                    ParcelNumber = p.ParcelNumber, LegalDescription = p.LegalDescription
                };
                orderRepo.AddProperty(property);
                order.OrderProperties.Add(new OrderProperty { Property = property, IsPrimary = true, SequenceNo = 1 });
                orderRepo.AdvanceStatus(order, OrderStatus.PropertyAdded);
                await orderRepo.SaveAsync();
            }

            if (req.Party is not null && req.Party.PartyName.Length > 0)
            {
                var pd = req.Party;
                var party = new Party { PartyName = pd.PartyName, PartyType = pd.PartyType, Email = pd.Email, Phone = pd.Phone };
                orderRepo.AddParty(party);
                await orderRepo.SaveAsync();
                order.OrderParties.Add(new OrderParty { PartyId = party.Id, Role = pd.Role, IsPrimary = true });
                orderRepo.AdvanceStatus(order, OrderStatus.PartiesAdded);
                await orderRepo.SaveAsync();
            }

            if (req.Loan is { } l && (l.LoanAmount != null || l.LoanType != null))
            {
                long? lenderPartyId = null;
                if (!string.IsNullOrWhiteSpace(l.LenderName))
                {
                    var lenderParty = new Party { PartyName = l.LenderName, PartyType = PartyType.Bank };
                    orderRepo.AddParty(lenderParty);
                    await orderRepo.SaveAsync();
                    lenderPartyId = lenderParty.Id;
                }
                order.OrderLoans.Add(new OrderLoan
                {
                    LenderPartyId = lenderPartyId,
                    LoanNumber = GenerateLoanNumber(),
                    LoanAmount = l.LoanAmount, LoanType = l.LoanType,
                    LienPosition = l.LienPosition, LoanSequence = 1
                });
                orderRepo.AdvanceStatus(order, OrderStatus.ReadyForTitleSearch);
                await orderRepo.SaveAsync();
            }

            order.UpdatedAtUtc = DateTime.UtcNow;
            await orderRepo.SaveAsync();
            await orderRepo.CommitTransactionAsync(tx);
            return ToSummary(order);
        }
        catch
        {
            await orderRepo.RollbackTransactionAsync(tx);
            throw;
        }
    }

    private static string GenerateOrderNumber() =>
        $"NCS-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..6].ToUpper()}";

    private static string GenerateLoanNumber() =>
        $"LOAN-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..6].ToUpper()}";

    private static OrderSummaryResponse ToSummary(Order o)
    {
        var primary = o.OrderProperties?.FirstOrDefault(p => p.IsPrimary)?.Property
                   ?? o.OrderProperties?.FirstOrDefault()?.Property;
        return new(o.PublicId, o.OrderNumber, o.TransactionType.ToString(), o.State,
            o.ZipCode, o.PurchasePrice, o.EstimatedClosingDate, o.Status.ToString(),
            o.CreatedAtUtc, o.UpdatedAtUtc, primary?.City, primary?.AddressLine1);
    }

    private static OrderDetailResponse ToDetail(Order o) => new(
        o.PublicId, o.OrderNumber, o.TransactionType.ToString(), o.State,
        o.ZipCode, o.PurchasePrice, o.EstimatedClosingDate, o.Status.ToString(),
        o.Notes, o.CreatedAtUtc, o.UpdatedAtUtc,
        o.OrderParties.Where(op => op.IsActive).Select(op => new OrderPartyResponse(
            op.Id, op.Party.PublicId, op.Party.PartyName, op.Party.PartyType.ToString(),
            op.Role.ToString(), op.IsPrimary, op.Party.Email, op.Party.Phone)).ToList(),
        o.OrderProperties.Select(op => new OrderPropertyResponse(
            op.Id, op.PropertyId, op.Property.AddressLine1, op.Property.City, op.Property.State,
            op.Property.ZipCode, op.Property.ParcelNumber, op.Property.PropertyType?.ToString(), op.IsPrimary)).ToList(),
        o.OrderLoans.Select(l => new OrderLoanResponse(
            l.Id, l.LoanSequence, l.LenderParty?.PartyName, l.LoanAmount,
            l.LoanType?.ToString(), l.LienPosition?.ToString(), l.LoanNumber)).ToList(),
        o.StatusHistory.OrderBy(h => h.ChangedAtUtc).Select(h => new OrderStatusHistoryResponse(
            h.Status.ToString(), h.FromStatus?.ToString(), h.Reason, h.ChangedAtUtc)).ToList());
}
