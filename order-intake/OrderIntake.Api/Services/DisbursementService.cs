using OrderIntake.Api.Controllers;
using OrderIntake.Api.Middleware;
using OrderIntake.Api.Models;
using OrderIntake.Api.Repositories;

namespace OrderIntake.Api.Services;

public class DisbursementService(
    IDisbursementRepository disbursementRepo,
    IFundingRepository fundingRepo,
    IRecordingRepository recordingRepo,
    IOrderRepository orderRepo,
    ILogger<DisbursementService> logger) : IDisbursementService
{
    public async Task<List<DisbursementSummary>> GetDisbursementsAsync(Guid orderId)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");
        var records = await disbursementRepo.GetByOrderAsync(order.Id);
        return records.Select(ToSummary).ToList();
    }

    public async Task<DisbursementSummary> CreateDisbursementAsync(Guid orderId, CreateDisbursementRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");

        var fundingRecord = await fundingRepo.GetConfirmedByOrderAsync(order.Id);
        if (fundingRecord is null)
            throw new NcsBusinessRuleException("RULE-7",
                "Disbursement blocked: good funds have not been confirmed in the trust account");

        var recordingOrder = await recordingRepo.GetLatestByOrderAsync(order.Id);
        if (recordingOrder is not null &&
            recordingOrder.ClosingBranch != ClosingBranch.BranchA_NYStyle &&
            recordingOrder.Status != RecordingStatus.Recorded)
        {
            throw new NcsBusinessRuleException("RULE-33",
                $"Disbursement blocked: {recordingOrder.ClosingBranch} requires recording " +
                "to be confirmed before any disbursement (except recording fees and taxes)");
        }

        var record = new DisbursementRecord
        {
            OrderId = order.Id,
            DisbursementNumber = GenerateDisbursementNumber(),
            Status = DisbursementStatus.Pending,
            PayeeName = req.PayeeName,
            PayeeType = req.PayeeType,
            Amount = req.Amount,
            Method = req.Method,
            BankName = req.BankName,
            RoutingNumber = req.RoutingNumber,
            AccountNumber = req.AccountNumber,
            Notes = req.Notes
        };

        await disbursementRepo.AddAsync(record);
        orderRepo.AdvanceStatus(order, OrderStatus.DisbursementInProgress);
        await disbursementRepo.SaveAsync();

        logger.LogInformation("Disbursement {DisbursementNumber} created for order {OrderNumber}. Payee: {Payee}, Amount: {Amount:C}",
            record.DisbursementNumber, order.OrderNumber, req.PayeeName, req.Amount);

        return ToSummary(record);
    }

    public async Task<object> AuthorizeAsync(Guid orderId, long disbursementId)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");
        var record = await disbursementRepo.GetByIdAsync(disbursementId, order.Id);
        if (record is null) throw new NcsNotFoundException($"Disbursement {disbursementId} not found");

        if (record.Status != DisbursementStatus.Pending)
            throw new NcsValidationException($"Cannot authorize disbursement in status: {record.Status}");

        record.Status = DisbursementStatus.Authorized;
        record.AuthorizedAtUtc = DateTime.UtcNow;
        record.UpdatedAtUtc = DateTime.UtcNow;
        await disbursementRepo.SaveAsync();

        logger.LogInformation("Disbursement {Number} AUTHORIZED for order {OrderNumber}",
            record.DisbursementNumber, order.OrderNumber);

        return new { message = "Disbursement authorized", authorizedAt = record.AuthorizedAtUtc };
    }

    public async Task<object> CompleteAsync(Guid orderId, long disbursementId, CompleteDisbursementRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");
        var record = await disbursementRepo.GetByIdAsync(disbursementId, order.Id);
        if (record is null) throw new NcsNotFoundException($"Disbursement {disbursementId} not found");

        if (record.Status != DisbursementStatus.Authorized && record.Status != DisbursementStatus.Processing)
            throw new NcsValidationException($"Cannot complete disbursement in status: {record.Status}");

        record.Status = DisbursementStatus.Completed;
        record.WimsOutgoingId = req.WimsOutgoingId;
        record.WireConfirmedAtUtc = DateTime.UtcNow;
        record.DisbursedAtUtc = DateTime.UtcNow;
        record.UpdatedAtUtc = DateTime.UtcNow;

        var allComplete = await disbursementRepo.AllOthersCompleteAsync(order.Id, disbursementId);
        if (allComplete) orderRepo.AdvanceStatus(order, OrderStatus.DisbursementComplete);

        await disbursementRepo.SaveAsync();

        logger.LogInformation("Disbursement {Number} COMPLETED for order {OrderNumber}",
            record.DisbursementNumber, order.OrderNumber);

        return new { message = "Disbursement completed", disbursedAt = record.DisbursedAtUtc };
    }

    private static string GenerateDisbursementNumber() =>
        $"DSB-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..6].ToUpper()}";

    private static DisbursementSummary ToSummary(DisbursementRecord d) =>
        new(d.Id, d.DisbursementNumber, d.Status.ToString(), d.PayeeName,
            d.PayeeType.ToString(), d.Amount, d.Method.ToString(),
            d.AuthorizedAtUtc, d.DisbursedAtUtc, d.WimsOutgoingId, d.CreatedAtUtc);
}
