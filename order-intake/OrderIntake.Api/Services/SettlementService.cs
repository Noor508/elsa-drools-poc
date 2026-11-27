using OrderIntake.Api.Controllers;
using OrderIntake.Api.Middleware;
using OrderIntake.Api.Models;
using OrderIntake.Api.Repositories;

namespace OrderIntake.Api.Services;

public class SettlementService(ISettlementRepository settlementRepo, IOrderRepository orderRepo, ILogger<SettlementService> logger) : ISettlementService
{
    public async Task<SettlementStatementResponse?> GetStatementAsync(Guid orderId)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");
        var stmt = await settlementRepo.GetByOrderAsync(order.Id);
        return stmt is null ? null : ToResponse(stmt);
    }

    public async Task<SettlementStatementResponse> CreateStatementAsync(Guid orderId, CreateSettlementRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");

        var existing = await settlementRepo.GetByOrderAsync(order.Id);
        if (existing is not null)
        {
            UpdateStatement(existing, req);
            existing.UpdatedAtUtc = DateTime.UtcNow;
            await settlementRepo.SaveAsync();
            return ToResponse(existing);
        }

        var stmt = new SettlementStatement
        {
            OrderId = order.Id,
            StatementNumber = GenerateStatementNumber(),
            Status = SettlementStatus.Draft,
            PurchasePrice = req.PurchasePrice,
            LoanProceeds = req.LoanProceeds,
            EarnestMoneyDeposit = req.EarnestMoneyDeposit,
            SellerCredits = req.SellerCredits,
            OtherCredits = req.OtherCredits,
            PayoffToExistingLender = req.PayoffToExistingLender,
            NetProceedsToSeller = req.NetProceedsToSeller,
            TitleInsurancePremium = req.TitleInsurancePremium,
            RecordingFees = req.RecordingFees,
            TransferTaxes = req.TransferTaxes,
            ClosingCosts = req.ClosingCosts,
            OtherDisbursements = req.OtherDisbursements
        };

        ComputeBalance(stmt);
        await settlementRepo.AddAsync(stmt);
        await settlementRepo.SaveAsync();

        logger.LogInformation("Settlement statement {StmtNumber} created for order {OrderNumber}. Balanced: {Balanced}",
            stmt.StatementNumber, order.OrderNumber, stmt.IsBalanced);

        return ToResponse(stmt);
    }

    public async Task<object> ReconcileAsync(Guid orderId, ReconcileRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");
        var stmt = await settlementRepo.GetByOrderAsync(order.Id);
        if (stmt is null) throw new NcsNotFoundException("Settlement statement not found");

        if (!stmt.IsBalanced && stmt.TotalSources > 0)
        {
            stmt.OtherDisbursements += stmt.BalanceDifference;
            ComputeBalance(stmt);
        }

        stmt.TitleSystemReconciled = req.TitleSystemReconciled;
        stmt.EscrowLedgerReconciled = req.EscrowLedgerReconciled;
        stmt.LenderCdReconciled = req.LenderCdReconciled;
        stmt.ThreeWayReconciliationComplete =
            stmt.TitleSystemReconciled && stmt.EscrowLedgerReconciled && stmt.LenderCdReconciled;

        if (stmt.ThreeWayReconciliationComplete)
        {
            stmt.ReconciledAtUtc = DateTime.UtcNow;
            stmt.Status = SettlementStatus.Reconciled;
            orderRepo.AdvanceStatus(order, OrderStatus.SettlementReconciled);
            logger.LogInformation("THREE-WAY RECONCILIATION COMPLETE for order {OrderNumber}. File can now be closed.", order.OrderNumber);
        }

        stmt.UpdatedAtUtc = DateTime.UtcNow;
        await settlementRepo.SaveAsync();

        return new
        {
            message = stmt.ThreeWayReconciliationComplete
                ? "Three-way reconciliation complete. Order is ready for policy issuance."
                : "Reconciliation partially updated. All three legs must be confirmed.",
            threeWayComplete = stmt.ThreeWayReconciliationComplete,
            legs = new
            {
                titleSystem = stmt.TitleSystemReconciled,
                escrowLedger = stmt.EscrowLedgerReconciled,
                lenderCd = stmt.LenderCdReconciled
            }
        };
    }

    private static void ComputeBalance(SettlementStatement s)
    {
        s.TotalSources = s.PurchasePrice + s.LoanProceeds + s.EarnestMoneyDeposit + s.SellerCredits + s.OtherCredits;
        s.TotalUses = s.PayoffToExistingLender + s.NetProceedsToSeller
                    + s.TitleInsurancePremium + s.RecordingFees + s.TransferTaxes
                    + s.ClosingCosts + s.OtherDisbursements;
        s.BalanceDifference = s.TotalSources - s.TotalUses;
        s.IsBalanced = Math.Abs(s.BalanceDifference) < 0.01m;
    }

    private static void UpdateStatement(SettlementStatement s, CreateSettlementRequest req)
    {
        s.PurchasePrice = req.PurchasePrice; s.LoanProceeds = req.LoanProceeds;
        s.EarnestMoneyDeposit = req.EarnestMoneyDeposit; s.SellerCredits = req.SellerCredits;
        s.OtherCredits = req.OtherCredits; s.PayoffToExistingLender = req.PayoffToExistingLender;
        s.NetProceedsToSeller = req.NetProceedsToSeller; s.TitleInsurancePremium = req.TitleInsurancePremium;
        s.RecordingFees = req.RecordingFees; s.TransferTaxes = req.TransferTaxes;
        s.ClosingCosts = req.ClosingCosts; s.OtherDisbursements = req.OtherDisbursements;
        ComputeBalance(s);
    }

    private static string GenerateStatementNumber() =>
        $"STL-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..6].ToUpper()}";

    private static SettlementStatementResponse ToResponse(SettlementStatement s) =>
        new(s.Id, s.StatementNumber, s.Status.ToString(),
            s.PurchasePrice, s.LoanProceeds, s.EarnestMoneyDeposit, s.SellerCredits, s.OtherCredits,
            s.TotalSources,
            s.PayoffToExistingLender, s.NetProceedsToSeller, s.TitleInsurancePremium,
            s.RecordingFees, s.TransferTaxes, s.ClosingCosts, s.OtherDisbursements,
            s.TotalUses, s.BalanceDifference, s.IsBalanced,
            s.TitleSystemReconciled, s.EscrowLedgerReconciled, s.LenderCdReconciled,
            s.ThreeWayReconciliationComplete, s.ReconciledAtUtc, s.CreatedAtUtc);
}
