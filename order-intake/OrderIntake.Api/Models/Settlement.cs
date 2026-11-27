namespace OrderIntake.Api.Models;

/// <summary>
/// Stage 15 — Settlement &amp; Revenue Capture.
/// The settlement statement (HUD-1 / ALTA Settlement Statement) balances all
/// sources and uses of funds. Three-way reconciliation is mandatory before closeout:
///   Title system totals = Escrow ledger totals = Lender closing disclosure totals.
///
/// Business Rule 25 (High): Settlement statement must balance (sources = uses).
/// Business Rule 40 (High): Three-way reconciliation mandatory before file closeout.
/// </summary>
public class SettlementStatement
{
    public long Id { get; set; }
    public long OrderId { get; set; }

    public string StatementNumber { get; set; } = string.Empty;
    public SettlementStatus Status { get; set; } = SettlementStatus.Draft;

    // ── Sources (money coming in) ─────────────────────────────────────────
    public decimal PurchasePrice { get; set; }
    public decimal LoanProceeds { get; set; }
    public decimal EarnestMoneyDeposit { get; set; }
    public decimal SellerCredits { get; set; }
    public decimal OtherCredits { get; set; }

    /// <summary>Computed: sum of all sources. Set by service layer.</summary>
    public decimal TotalSources { get; set; }

    // ── Uses (money going out) ─────────────────────────────────────────────
    public decimal PayoffToExistingLender { get; set; }
    public decimal NetProceedsToSeller { get; set; }
    public decimal TitleInsurancePremium { get; set; }
    public decimal RecordingFees { get; set; }
    public decimal TransferTaxes { get; set; }
    public decimal ClosingCosts { get; set; }
    public decimal OtherDisbursements { get; set; }

    /// <summary>Computed: sum of all uses. Set by service layer.</summary>
    public decimal TotalUses { get; set; }

    /// <summary>
    /// Difference between sources and uses — must be zero for statement to balance.
    /// Non-zero balance blocks file closeout.
    /// </summary>
    public decimal BalanceDifference { get; set; }
    public bool IsBalanced { get; set; } = false;

    // ── Three-way reconciliation ──────────────────────────────────────────
    public bool TitleSystemReconciled { get; set; } = false;
    public bool EscrowLedgerReconciled { get; set; } = false;
    public bool LenderCdReconciled { get; set; } = false;

    /// <summary>All three legs confirmed — file can proceed to closeout.</summary>
    public bool ThreeWayReconciliationComplete { get; set; } = false;
    public DateTime? ReconciledAtUtc { get; set; }
    public long? ReconciledByUserId { get; set; }

    // ── Revenue capture ───────────────────────────────────────────────────
    /// <summary>Premium remitted to Stewart (underwriter) — tracked for revenue reporting.</summary>
    public decimal? PremiumRemitted { get; set; }
    public DateTime? PremiumRemittedAtUtc { get; set; }

    /// <summary>Source: NCS (settlement fees) + PAPI (premium endorsements).</summary>
    public string? PapiSettlementId { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public Order Order { get; set; } = null!;
}
