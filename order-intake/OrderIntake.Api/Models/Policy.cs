namespace OrderIntake.Api.Models;

/// <summary>
/// Stage 16 — Final Policy, Jacket &amp; Endorsements.
///
/// Business Rule 42 (High): Policy ISSUES ONLY WHEN BOTH conditions are met:
///   1. Recording is confirmed (deed and mortgage recorded)
///   2. All Schedule B-I Requirements are satisfied or waived
///
/// Business Rule 22-23 (High): Policy must be issued within 30 days of the
/// LATER of: settlement date OR B-I satisfaction date.
///
/// Integration: Stewart Connect is used for jacket/policy generation and
/// endorsement attachment (CPL, applicable underwriter services).
/// </summary>
public class TitlePolicy
{
    public long Id { get; set; }
    public long OrderId { get; set; }

    public string PolicyNumber { get; set; } = string.Empty;
    public PolicyStatus Status { get; set; } = PolicyStatus.Pending;
    public PolicyType PolicyType { get; set; }  // OwnersPolicy, LoanPolicy

    // ── Coverage details ──────────────────────────────────────────────────
    public decimal InsuredAmount { get; set; }
    public string? InsuredName { get; set; }

    /// <summary>Legal description of insured estate (from title commitment Schedule A).</summary>
    public string? LegalDescription { get; set; }

    public string? PolicyForm { get; set; }  // e.g. "ALTA 2006", "ALTA 2021"

    // ── Deadline tracking (Business Rule 22-23) ───────────────────────────
    public DateOnly? SettlementDate { get; set; }
    public DateOnly? BiRequirementsSatisfiedDate { get; set; }

    /// <summary>
    /// 30-day issuance deadline — later of settlement date or B-I satisfaction date.
    /// System raises an alert when today &gt; IssuanceDeadline and policy not yet issued.
    /// </summary>
    public DateOnly? IssuanceDeadline { get; set; }

    // ── Stewart Connect (jacket service) ──────────────────────────────────
    /// <summary>
    /// Stewart Connect is the external jacket/policy generation service.
    /// JacketId links this policy to the jacket created in Stewart Connect.
    /// </summary>
    public string? StewartConnectJacketId { get; set; }
    public string? StewartConnectStatus { get; set; }

    // ── Endorsements ──────────────────────────────────────────────────────
    public DateTime? IssuedAtUtc { get; set; }
    public long? IssuedByUserId { get; set; }
    public string? Notes { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public Order Order { get; set; } = null!;
    public ICollection<PolicyEndorsement> Endorsements { get; set; } = [];
}

/// <summary>
/// An endorsement modifies or extends the coverage of a title policy.
/// Examples: ALTA 3.1 (Zoning), ALTA 8.1 (Environmental), ALTA 9 (Restrictions).
/// Endorsement pricing sourced from PAPI.
/// </summary>
public class PolicyEndorsement
{
    public long Id { get; set; }
    public long TitlePolicyId { get; set; }

    public string EndorsementCode { get; set; } = string.Empty;  // e.g. "ALTA 3.1"
    public string EndorsementName { get; set; } = string.Empty;
    public decimal Premium { get; set; }
    public bool IsAttached { get; set; } = false;

    public TitlePolicy TitlePolicy { get; set; } = null!;
}
