using OrderIntake.Api.Controllers;
using OrderIntake.Api.Middleware;
using OrderIntake.Api.Models;
using OrderIntake.Api.Repositories;

namespace OrderIntake.Api.Services;

public class ReconciliationService(
    IReconciliationRepository reconciliationRepo,
    IRecordingRepository recordingRepo,
    IDisbursementRepository disbursementRepo,
    ISettlementRepository settlementRepo,
    IPolicyRepository policyRepo,
    IDeliveryRepository deliveryRepo,
    IOrderRepository orderRepo,
    ILogger<ReconciliationService> logger) : IReconciliationService
{
    public async Task<FileReconciliationResponse?> GetReconciliationAsync(Guid orderId)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");
        var rec = await reconciliationRepo.GetByOrderAsync(order.Id);
        return rec is null ? null : ToResponse(rec);
    }

    public async Task<FileReconciliationResponse> StartReconciliationAsync(Guid orderId)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");

        var recording = await recordingRepo.GetLatestByOrderAsync(order.Id);
        var allDisbursements = await disbursementRepo.GetByOrderAsync(order.Id);
        var settlement = await settlementRepo.GetByOrderAsync(order.Id);
        var policy = await policyRepo.GetIssuedByOrderAsync(order.Id);
        var delivery = await deliveryRepo.GetDeliveredByOrderAsync(order.Id);

        var existing = await reconciliationRepo.GetByOrderAsync(order.Id);
        if (existing is not null)
        {
            existing.RecordingConfirmed = recording?.Status == RecordingStatus.Recorded;
            existing.AllDisbursementsComplete = allDisbursements.Count > 0
                && allDisbursements.All(d => d.Status == DisbursementStatus.Completed);
            existing.SettlementBalanced = settlement?.ThreeWayReconciliationComplete ?? false;
            existing.PremiumRemitted = settlement?.PremiumRemittedAtUtc.HasValue ?? false;
            existing.PolicyIssued = policy != null;
            existing.DocumentsDelivered = delivery != null;
            existing.TrustAccountClear = existing.AllDisbursementsComplete && existing.SettlementBalanced;
            existing.TrustAccountBalance = existing.TrustAccountClear ? 0m : -1m;
            await reconciliationRepo.SaveAsync();
            return ToResponse(existing);
        }

        var rec = new FileReconciliation
        {
            OrderId = order.Id,
            ReconciliationNumber = GenerateReconciliationNumber(),
            Status = FileReconciliationStatus.InProgress,
            RecordingConfirmed = recording?.Status == RecordingStatus.Recorded,
            AllDisbursementsComplete = allDisbursements.Count > 0
                && allDisbursements.All(d => d.Status == DisbursementStatus.Completed),
            SettlementBalanced = settlement?.ThreeWayReconciliationComplete ?? false,
            PremiumRemitted = settlement?.PremiumRemittedAtUtc.HasValue ?? false,
            PolicyIssued = policy != null,
            DocumentsDelivered = delivery != null,
            RetentionYears = DetermineRetentionYears(order.State)
        };
        rec.TrustAccountClear = rec.AllDisbursementsComplete && rec.SettlementBalanced;
        rec.TrustAccountBalance = rec.TrustAccountClear ? 0m : -1m;

        await reconciliationRepo.AddAsync(rec);
        await reconciliationRepo.SaveAsync();

        logger.LogInformation("File reconciliation started for order {OrderNumber}", order.OrderNumber);
        return ToResponse(rec);
    }

    public async Task<object> CloseFileAsync(Guid orderId, CloseFileRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");
        var rec = await reconciliationRepo.GetByOrderAsync(order.Id);
        if (rec is null) throw new NcsNotFoundException("Reconciliation record not found. Start reconciliation first.");

        var failures = new List<string>();
        if (!rec.RecordingConfirmed) failures.Add("Recording not confirmed");
        if (!rec.AllDisbursementsComplete) failures.Add("Not all disbursements are complete");
        if (!rec.SettlementBalanced) failures.Add("Settlement statement not balanced/reconciled (3-way)");
        if (!rec.PolicyIssued) failures.Add("No title policy has been issued");
        if (!rec.DocumentsDelivered) failures.Add("Documents have not been delivered");
        if (!rec.TrustAccountClear) failures.Add("Trust account balance is not zero");

        if (failures.Count > 0)
            throw new NcsBusinessRuleException("RULE-CLOSE",
                $"Cannot close file. {failures.Count} issue(s) must be resolved: " +
                string.Join("; ", failures));

        rec.Status = FileReconciliationStatus.Closed;
        rec.ClosedAtUtc = DateTime.UtcNow;
        rec.ClosureNotes = req.ClosureNotes;
        rec.RetentionExpiresOn = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(rec.RetentionYears);
        rec.UpdatedAtUtc = DateTime.UtcNow;
        orderRepo.AdvanceStatus(order, OrderStatus.FileClosed);
        await reconciliationRepo.SaveAsync();

        logger.LogInformation("FILE CLOSED: Order {OrderNumber}. Retention expires: {RetentionDate}",
            order.OrderNumber, rec.RetentionExpiresOn);

        return new
        {
            message = "File closed successfully",
            closedAt = rec.ClosedAtUtc,
            retentionExpiresOn = rec.RetentionExpiresOn,
            retentionYears = rec.RetentionYears
        };
    }

    public async Task<ClosureReadinessResponse> GetClosureReadinessAsync(Guid orderId)
    {
        var order = await orderRepo.FindWithDetailsAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");

        var recording = await recordingRepo.GetLatestByOrderAsync(order.Id);
        var disbursements = await disbursementRepo.GetByOrderAsync(order.Id);
        var settlement = await settlementRepo.GetByOrderAsync(order.Id);
        var policy = await policyRepo.GetIssuedByOrderAsync(order.Id);
        var delivery = await deliveryRepo.GetDeliveredByOrderAsync(order.Id);
        var rec = await reconciliationRepo.GetByOrderAsync(order.Id);

        var items = new List<ReadinessItem>
        {
            new("Recording Confirmed", recording?.Status == RecordingStatus.Recorded,
                recording?.Status == RecordingStatus.Recorded ? "Complete" : "Deed/mortgage not yet recorded"),
            new("Disbursements Complete",
                disbursements.Count > 0 && disbursements.All(d => d.Status == DisbursementStatus.Completed),
                $"{disbursements.Count(d => d.Status == DisbursementStatus.Completed)}/{disbursements.Count} disbursements completed"),
            new("Settlement Reconciled", settlement?.ThreeWayReconciliationComplete ?? false,
                settlement?.ThreeWayReconciliationComplete == true ? "3-way reconciliation complete" : "Not reconciled"),
            new("Policy Issued", policy != null, policy != null ? $"Policy {policy.PolicyNumber}" : "No policy issued"),
            new("Documents Delivered", delivery != null, delivery != null ? "Delivery confirmed" : "Not delivered"),
            new("Trust Account Clear", rec?.TrustAccountClear ?? false,
                rec?.TrustAccountClear == true ? "Balance $0" : "Trust account not yet cleared")
        };

        var allClear = items.All(i => i.IsComplete);
        return new ClosureReadinessResponse(
            order.OrderNumber, order.Status.ToString(), allClear,
            items.Count(i => i.IsComplete), items.Count, items);
    }

    private static int DetermineRetentionYears(string stateCode) =>
        stateCode?.ToUpper() switch { "CA" => 15, "TX" => 10, "NY" => 15, "FL" => 10, _ => 10 };

    private static string GenerateReconciliationNumber() =>
        $"RCN-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..6].ToUpper()}";

    private static FileReconciliationResponse ToResponse(FileReconciliation r) =>
        new(r.Id, r.ReconciliationNumber, r.Status.ToString(),
            r.RecordingConfirmed, r.AllDisbursementsComplete, r.SettlementBalanced,
            r.PremiumRemitted, r.PolicyIssued, r.DocumentsDelivered,
            r.TrustAccountBalance, r.TrustAccountClear,
            r.RetentionYears, r.RetentionExpiresOn,
            r.ClosedAtUtc, r.ClosureNotes, r.CreatedAtUtc);
}
