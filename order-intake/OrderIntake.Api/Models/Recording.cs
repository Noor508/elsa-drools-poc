namespace OrderIntake.Api.Models;

/// <summary>
/// Stage 13 — Recording / UCC Filing.
/// Manages submission of deeds, mortgages, and UCC-1 fixture filings to county recorders.
///
/// Business Rule 33 (Critical): The order of Recording vs. Disbursement is mandated by state law.
/// - Branch A (NY style): Disburse at table → Record later (gap endorsement covers risk)
/// - Branch B (Escrow states: CA, WA, NV, AZ): Record first → Then disburse
/// - Branch C (NC only, G.S. 45A-4): RECORD STRICTLY BEFORE ANY DISBURSEMENT
///
/// Integration: CSC (Corporation Service Company) handles electronic recording in supported counties.
/// </summary>
public class RecordingOrder
{
    public long Id { get; set; }
    public long OrderId { get; set; }

    public string RecordingNumber { get; set; } = string.Empty;
    public RecordingStatus Status { get; set; } = RecordingStatus.Pending;

    /// <summary>Jurisdiction determines which branch (A/B/C) applies — set from order state.</summary>
    public ClosingBranch ClosingBranch { get; set; }

    // ── Property recording details ────────────────────────────────────────
    public string? CountyName { get; set; }
    public string? StateCode { get; set; }

    public DateTime? SubmittedAtUtc { get; set; }
    public DateTime? RecordedAtUtc { get; set; }

    /// <summary>Instrument number assigned by the county recorder upon recording.</summary>
    public string? InstrumentNumber { get; set; }

    /// <summary>Book and page reference from county records (traditional counties).</summary>
    public string? BookAndPage { get; set; }

    // ── CSC (electronic recording) ────────────────────────────────────────
    /// <summary>
    /// CSC submission ID — CSC is used for e-recording in counties that support it.
    /// Tracks submission status: Submitted → Pending → Recorded → Rejected.
    /// </summary>
    public string? CscSubmissionId { get; set; }
    public string? CscStatus { get; set; }
    public string? CscRejectionReason { get; set; }
    public int ResubmissionCount { get; set; } = 0;

    // ── UCC Filing ────────────────────────────────────────────────────────
    /// <summary>
    /// Whether UCC-1 fixture filing is required (when personal property/equipment
    /// is included in the transaction). Requires dual filing:
    /// Secretary of State + county recorder.
    /// </summary>
    public bool UccFilingRequired { get; set; } = false;
    public string? UccFilingNumber { get; set; }
    public DateTime? UccFiledAtUtc { get; set; }

    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public Order Order { get; set; } = null!;
}
