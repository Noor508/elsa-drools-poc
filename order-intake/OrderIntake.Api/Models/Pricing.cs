namespace OrderIntake.Api.Models;

/// <summary>
/// Stage 8 — Pricing, Premiums, Fees &amp; Invoice.
/// Captures all fee lines for a title order: title insurance premiums,
/// search fees, recording fees, settlement charges, etc.
/// </summary>
public class PricingQuote
{
    public long Id { get; set; }
    public long OrderId { get; set; }

    /// <summary>Auto-generated quote reference, e.g. QT-20261105-ABC123.</summary>
    public string QuoteNumber { get; set; } = string.Empty;

    public PricingStatus Status { get; set; } = PricingStatus.Draft;

    // ── Core premium fields ──────────────────────────────────────────────
    /// <summary>Owner's title insurance premium (ALTA Owner's Policy).</summary>
    public decimal? OwnersPremium { get; set; }

    /// <summary>Lender's title insurance premium (ALTA Loan Policy).</summary>
    public decimal? LendersPremium { get; set; }

    /// <summary>Simultaneous issue discount applied when both policies issued together.</summary>
    public decimal? SimultaneousIssueDiscount { get; set; }

    // ── Fees ──────────────────────────────────────────────────────────────
    public decimal? TitleSearchFee { get; set; }
    public decimal? ExaminationFee { get; set; }
    public decimal? ClosingFee { get; set; }
    public decimal? SettlementFee { get; set; }
    public decimal? RecordingFees { get; set; }
    public decimal? TransferTaxes { get; set; }
    public decimal? EndorsementFees { get; set; }
    public decimal? WireTransferFee { get; set; }
    public decimal? CourierFee { get; set; }

    /// <summary>Computed total of all fee lines. Set by service layer before saving.</summary>
    public decimal TotalAmount { get; set; }

    public string? Notes { get; set; }

    /// <summary>
    /// Source used for premium calculation — PAPI (external rating engine) or Manual.
    /// Manager context: PAPI is Stewart's internal rating API for endorsement/premium pricing.
    /// </summary>
    public string PremiumSource { get; set; } = "PAPI";

    /// <summary>Raw response from PAPI stored for audit/dispute purposes.</summary>
    public string? PapiResponseJson { get; set; }

    public DateTime? ApprovedAtUtc { get; set; }
    public long? ApprovedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    // ── Navigation ────────────────────────────────────────────────────────
    public Order Order { get; set; } = null!;
    public ICollection<PricingFeeItem> FeeItems { get; set; } = [];
}

/// <summary>Itemized fee line within a pricing quote (supports variable fee schedules).</summary>
public class PricingFeeItem
{
    public long Id { get; set; }
    public long PricingQuoteId { get; set; }

    public string FeeCode { get; set; } = string.Empty;    // e.g. SEARCH, RECORD, ENDORSE
    public string FeeDescription { get; set; } = string.Empty;
    public FeeCategory Category { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public bool IsPaidByBuyer { get; set; } = true;
    public bool IsRequired { get; set; } = true;

    public PricingQuote PricingQuote { get; set; } = null!;
}
