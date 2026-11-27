namespace OrderIntake.Api.Models;

/// <summary>
/// Stage 18 — Reconciliation, Accounting &amp; File Closure.
///
/// Final stage of the NCS TPS 18-stage lifecycle.
///
/// Business Rule 40 (High): Three-way reconciliation must be complete (enforced in Stage 15)
/// before this stage can proceed to full file closure.
///
/// Checklist before closure:
///   - All documents recorded and confirmed
///   - All disbursements completed and confirmed
///   - Settlement statement balanced and reconciled
///   - Premium remitted to Stewart underwriter
///   - Policy(ies) issued
///   - Delivery confirmed
///   - File retention dates set per state law (typically 10-15 years for title records)
/// </summary>
public class FileReconciliation
{
    public long Id { get; set; }
    public long OrderId { get; set; }

    public string ReconciliationNumber { get; set; } = string.Empty;
    public FileReconciliationStatus Status { get; set; } = FileReconciliationStatus.InProgress;

    // ── Closure checklist ─────────────────────────────────────────────────
    public bool RecordingConfirmed { get; set; } = false;
    public bool AllDisbursementsComplete { get; set; } = false;
    public bool SettlementBalanced { get; set; } = false;
    public bool PremiumRemitted { get; set; } = false;
    public bool PolicyIssued { get; set; } = false;
    public bool DocumentsDelivered { get; set; } = false;

    // ── Trust account close-out ───────────────────────────────────────────
    /// <summary>Trust account balance must be zero before closure.</summary>
    public decimal TrustAccountBalance { get; set; } = 0;
    public bool TrustAccountClear { get; set; } = false;

    // ── Accounting ────────────────────────────────────────────────────────
    public decimal? TotalRevenue { get; set; }
    public decimal? TotalDisbursements { get; set; }
    public decimal? NetSettlementAmount { get; set; }

    // ── File retention ────────────────────────────────────────────────────
    /// <summary>
    /// Retention period in years — set per state law.
    /// Most states require 10-15 years for title records.
    /// </summary>
    public int RetentionYears { get; set; } = 10;
    public DateOnly? RetentionExpiresOn { get; set; }

    // ── Closure ───────────────────────────────────────────────────────────
    public DateTime? ClosedAtUtc { get; set; }
    public long? ClosedByUserId { get; set; }
    public string? ClosureNotes { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public Order Order { get; set; } = null!;
}
