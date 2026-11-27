using OrderIntake.Api.Controllers;
using OrderIntake.Api.Middleware;
using OrderIntake.Api.Models;
using OrderIntake.Api.Repositories;

namespace OrderIntake.Api.Services;

public class FundingService(IFundingRepository fundingRepo, IOrderRepository orderRepo, ILogger<FundingService> logger) : IFundingService
{
    public async Task<List<FundingRecordSummary>> GetFundingAsync(Guid orderId)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");
        var records = await fundingRepo.GetByOrderAsync(order.Id);
        return records.Select(ToSummary).ToList();
    }

    public async Task<FundingRecordSummary> CreateFundingRecordAsync(Guid orderId, CreateFundingRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");

        if (order.Status < OrderStatus.SigningComplete)
            throw new NcsBusinessRuleException("RULE-FUND-GATE",
                "Funding cannot be initiated until signing is complete (all documents executed)");

        var record = new FundingRecord
        {
            OrderId = order.Id,
            FundingNumber = GenerateFundingNumber(),
            Status = FundingStatus.Pending,
            LenderName = req.LenderName,
            LoanAmount = req.LoanAmount,
            LenderBankName = req.LenderBankName,
            LenderRoutingNumber = req.LenderRoutingNumber,
            LenderAccountNumber = req.LenderAccountNumber,
            WimsReferenceId = req.WimsReferenceId,
            Notes = req.Notes
        };

        await fundingRepo.AddAsync(record);
        orderRepo.AdvanceStatus(order, OrderStatus.FundingPending);
        await fundingRepo.SaveAsync();

        logger.LogInformation("Funding record {FundingNumber} created for order {OrderNumber}",
            record.FundingNumber, order.OrderNumber);

        return ToSummary(record);
    }

    public async Task<object> ReceiveWireAsync(Guid orderId, long fundingId, ReceiveWireRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");
        var record = await fundingRepo.GetByIdAsync(fundingId, order.Id);
        if (record is null) throw new NcsNotFoundException($"Funding record {fundingId} not found");

        if (record.Status != FundingStatus.Pending && record.Status != FundingStatus.WireInstructionsSent)
            throw new NcsValidationException($"Cannot receive wire in status: {record.Status}");

        record.AmountReceived = req.AmountReceived;
        record.ReceivedAtUtc = DateTime.UtcNow;
        record.WimsReferenceId = req.WimsReferenceId ?? record.WimsReferenceId;
        record.Status = FundingStatus.FundsReceived;
        record.UpdatedAtUtc = DateTime.UtcNow;
        await fundingRepo.SaveAsync();

        logger.LogInformation("Wire received for order {OrderNumber}: {Amount:C}", order.OrderNumber, req.AmountReceived);
        return new { message = "Wire receipt recorded", amountReceived = req.AmountReceived };
    }

    public async Task<object> ConfirmGoodFundsAsync(Guid orderId, long fundingId)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");
        var record = await fundingRepo.GetByIdAsync(fundingId, order.Id);
        if (record is null) throw new NcsNotFoundException($"Funding record {fundingId} not found");

        if (record.AmountReceived is null || record.AmountReceived <= 0)
            throw new NcsBusinessRuleException("RULE-7",
                "Cannot confirm good funds: no wire receipt has been recorded");

        if (record.GoodFundsConfirmed)
            throw new NcsValidationException("Good funds are already confirmed for this record");

        record.GoodFundsConfirmed = true;
        record.GoodFundsConfirmedAtUtc = DateTime.UtcNow;
        record.Status = FundingStatus.GoodFundsConfirmed;
        record.UpdatedAtUtc = DateTime.UtcNow;
        orderRepo.AdvanceStatus(order, OrderStatus.FundingConfirmed);
        await fundingRepo.SaveAsync();

        logger.LogInformation("GOOD FUNDS CONFIRMED for order {OrderNumber}: {Amount:C}. Disbursement is now authorized.",
            order.OrderNumber, record.AmountReceived);

        return new
        {
            message = "Good funds confirmed. Disbursement is now authorized.",
            confirmedAt = record.GoodFundsConfirmedAtUtc,
            amount = record.AmountReceived
        };
    }

    private static string GenerateFundingNumber() =>
        $"FND-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..6].ToUpper()}";

    private static FundingRecordSummary ToSummary(FundingRecord f) =>
        new(f.Id, f.FundingNumber, f.Status.ToString(), f.LenderName,
            f.LoanAmount, f.AmountReceived, f.GoodFundsConfirmed,
            f.ReceivedAtUtc, f.GoodFundsConfirmedAtUtc, f.WimsReferenceId, f.CreatedAtUtc);
}
