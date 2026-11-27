namespace OrderIntake.Api.Models;

/// <summary>
/// Stage 14 — Disbursement.
/// Controls the outgoing flow of money from the settlement agent's trust account.
///
/// Business Rule 36 (Critical): Disbursement gate — good funds MUST be confirmed
/// and (for Branch B/C states) recording MUST be confirmed before any wire goes out.
///
/// Integration: WIMS processes outgoing wires and checks; CertifiD verifies
/// payment instructions to prevent wire fraud (BEC attacks).
/// </summary>
public class DisbursementRecord
{
    public long Id { get; set; }
    public long OrderId { get; set; }

    public string DisbursementNumber { get; set; } = string.Empty;
    public DisbursementStatus Status { get; set; } = DisbursementStatus.Pending;

    // ── Recipient ─────────────────────────────────────────────────────────
    public string PayeeName { get; set; } = string.Empty;
    public DisbursementPayeeType PayeeType { get; set; }  // Seller, Lender, TitleCompany, etc.

    // ── Payment details ───────────────────────────────────────────────────
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public DisbursementMethod Method { get; set; }  // Wire, Check, ACH

    public string? BankName { get; set; }
    public string? RoutingNumber { get; set; }
    public string? AccountNumber { get; set; }  // Encrypted at rest in production
    public string? CheckNumber { get; set; }

    // ── WIMS integration ──────────────────────────────────────────────────
    /// <summary>
    /// WIMS (Wire &amp; Incoming Money System) reference for outgoing wire tracking.
    /// Used to confirm wire was sent and received.
    /// </summary>
    public string? WimsOutgoingId { get; set; }
    public DateTime? WireConfirmedAtUtc { get; set; }

    // ── CertifiD verification ─────────────────────────────────────────────
    /// <summary>
    /// CertifiD verifies that the payment instructions (bank/routing/account)
    /// match what the recipient provided — prevents BEC fraud.
    /// Must be verified before WIMS wire is initiated.
    /// </summary>
    public string? CertifiDVerificationId { get; set; }
    public bool PaymentInstructionsVerified { get; set; } = false;

    public DateTime? AuthorizedAtUtc { get; set; }
    public long? AuthorizedByUserId { get; set; }
    public DateTime? DisbursedAtUtc { get; set; }
    public string? Notes { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public Order Order { get; set; } = null!;
}
