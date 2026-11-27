namespace OrderIntake.Api.Models;

/// <summary>
/// Stage 12 — Funding &amp; Incoming Receipts.
/// Tracks lender wire instructions, incoming funds into the trust account,
/// and good-funds verification (a critical business gate).
///
/// Business Rule 7 (Critical): Disbursement MUST NOT occur until good funds
/// are confirmed in the trust account — irrevocable, collected, available.
/// This is enforced by GoodFundsConfirmed flag and integration with WIMS.
/// </summary>
public class FundingRecord
{
    public long Id { get; set; }
    public long OrderId { get; set; }

    public string FundingNumber { get; set; } = string.Empty;
    public FundingStatus Status { get; set; } = FundingStatus.Pending;

    // ── Wire instructions from lender ────────────────────────────────────
    public string? LenderName { get; set; }
    public decimal? LoanAmount { get; set; }
    public string? LenderBankName { get; set; }
    public string? LenderRoutingNumber { get; set; }
    public string? LenderAccountNumber { get; set; }

    // ── Incoming receipt (what actually arrived) ──────────────────────────
    public decimal? AmountReceived { get; set; }
    public DateTime? ReceivedAtUtc { get; set; }

    /// <summary>
    /// Wire reference from WIMS (Wire &amp; Incoming Money System).
    /// Used to match incoming wire to this order's funding record.
    /// </summary>
    public string? WimsReferenceId { get; set; }

    /// <summary>
    /// CRITICAL GATE — funds are confirmed as good (irrevocable, collected).
    /// No disbursement can proceed until this is true.
    /// Manager context: This prevents "kiting" and wire fraud.
    /// </summary>
    public bool GoodFundsConfirmed { get; set; } = false;
    public DateTime? GoodFundsConfirmedAtUtc { get; set; }
    public long? ConfirmedByUserId { get; set; }

    // ── CertifiD payment verification ─────────────────────────────────────
    /// <summary>
    /// CertifiD is used to verify payment instructions and prevent
    /// Business Email Compromise (BEC) fraud on wire transfers.
    /// </summary>
    public string? CertifiDVerificationId { get; set; }
    public bool PaymentInstructionsVerified { get; set; } = false;

    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public Order Order { get; set; } = null!;
}
