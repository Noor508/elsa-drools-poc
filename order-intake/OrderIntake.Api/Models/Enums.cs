namespace OrderIntake.Api.Models;

// ── Transaction types ─────────────────────────────────────────────────────────
public enum TransactionType
{
    Purchase,
    Refinance,
    Construction,
    HELOCEquity,         // Home Equity Line of Credit
    CommercialAcquisition,
    Sale1031Exchange,    // IRS 1031 like-kind exchange
    REO                  // Real Estate Owned (bank-owned property)
}

/// <summary>
/// Full 18-stage NCS TPS order lifecycle status.
/// Each status maps to a stage in the TPS business flow diagram.
/// Statuses are ordered — higher numeric value = later in lifecycle.
/// </summary>
public enum OrderStatus
{
    // ── Setup stages (1-3) ────────────────────────────────────────────────
    Draft                   = 0,
    Opened                  = 10,   // Stage 2: Order file created
    PartiesAdded            = 20,   // Stage 3: Parties/roles set up
    PropertyAdded           = 30,   // Stage 3: Property/parcels added
    ReadyForTitleSearch     = 40,   // Stage 3: Loans added, ready to proceed

    // ── Title production stages (4-9) ─────────────────────────────────────
    ScreeningInProgress     = 50,   // Stage 4: Compliance & identity screening
    ScreeningComplete       = 60,
    TitleSearchOrdered      = 70,   // Stage 5: Title/UCC search ordered
    TitleSearchComplete     = 80,
    ExaminationInProgress   = 90,   // Stage 6: Examination & findings
    ExaminationComplete     = 100,
    CommitmentDraft         = 110,  // Stage 7: Pro Forma/Commitment prep
    CommitmentIssued        = 120,
    PricingDraft            = 125,  // Stage 8 (Pricing): Fee quote created
    PricingApproved         = 130,  // Stage 8 (Pricing): Fees approved
    UnderwritingInProgress  = 140,  // Stage 9: Underwriting review
    UnderwritingApproved    = 150,

    // ── Closing stages (10-14) ─────────────────────────────────────────────
    DocumentsExchanged      = 160,  // Stage 10: Attorney/client doc exchange
    SigningScheduled        = 170,  // Stage 11: Signing appointment set
    SigningComplete         = 180,  // Stage 11: All documents executed
    FundingPending          = 190,  // Stage 12: Waiting for lender wire
    FundingConfirmed        = 200,  // Stage 12: Good funds confirmed (gate)
    RecordingSubmitted      = 210,  // Stage 13: Sent to county recorder
    RecordingConfirmed      = 220,  // Stage 13: Instruments recorded
    DisbursementInProgress  = 230,  // Stage 14: Wires/checks going out
    DisbursementComplete    = 240,  // Stage 14: All funds disbursed

    // ── Post-closing stages (15-18) ───────────────────────────────────────
    SettlementReconciled    = 250,  // Stage 15: Statement balanced + reconciled
    PolicyIssued            = 260,  // Stage 16: Final policy jacket issued
    DocumentsDelivered      = 270,  // Stage 17: Package delivered to parties
    FileClosed              = 280,  // Stage 18: Reconciliation complete, file closed
    FileArchived            = 290,  // Stage 18: File archived per retention policy

    // ── Terminal non-closing statuses ────────────────────────────────────
    Cancelled               = 900,
    OnHold                  = 910
}

public enum PartyRole
{
    Buyer,
    Seller,
    Lender,
    SettlementAgent,
    BorrowingEntity,
    TitleOfficer
}

public enum PartyType { Individual, Company, LawFirm, Bank, TitleCompany }

public enum PropertyType { Commercial, Industrial, Office, Retail, MultiFamily, Land, Mixed }

public enum LoanType { Conventional, FHA, VA, Commercial, Bridge, Construction }

public enum LienPosition { First, Second, Third }

// Stage 4 — Compliance & Identity Screening
public enum ScreeningType { OFAC, AML, Identity, BankVerification }

public enum ScreeningStatus { Pending, Passed, Failed, ManualReview }

// Stage 5 — Title Search
public enum SearchType { FullTitle, BringDown, UCC, Tax, Judgment }

public enum SearchStatus { Ordered, InProgress, Received, Complete }

// Stage 6 — Examination & Findings
public enum FindingType
{
    MortgageLien,
    TaxLien,
    MechanicsLien,
    JudgmentLien,
    Easement,
    CovenantRestriction,
    BoundaryIssue,
    OwnershipGap,
    UCC,
    Other
}

public enum FindingStatus { Open, Resolved, WaivedByBuyer, ScheduledAsException }

public enum FindingPriority
{
    RequiresToCure,       // Must fix before closing — Schedule B-I
    ScheduleBII,          // Known exception — will appear in policy
    Informational         // FYI only
}

public enum ExaminationStatus { InProgress, Complete, RequiresUnderwriting }

// Stage 7 — Title Commitment
public enum CommitmentStatus { Draft, PendingReview, Issued, Revised }

public enum ScheduleBType { Requirement, Exception }

public enum ScheduleBItemStatus { Open, InProgress, Cleared, Waived, Exception }

// Stage 8 — Underwriting
public enum UnderwritingStatus { InProgress, Approved, ConditionalApproval, Escalated }

public enum UnderwritingRequirementStatus { Open, InProgress, Cleared, Waived }

// Stage 8 (Pricing) — Pricing, Premiums, Fees & Invoice
public enum PricingStatus { Draft, Submitted, Approved, Revised, Invoiced }

public enum FeeCategory
{
    TitleInsurancePremium,
    SearchAndExamination,
    ClosingAndSettlement,
    RecordingAndTransfer,
    Endorsement,
    WireAndCourier,
    GovernmentFee,
    Other
}

// Stage 10 — Document Exchange
public enum DocumentPackageStatus { Pending, Assembled, Sent, Acknowledged }

public enum DocumentPackageType { PreClosing, ClosingPackage, PostClosing }

public enum DeliveryMethod { Email, Portal, Physical, StewartConnect, Fax }

// Stage 11 — Signing
public enum SigningStatus { Scheduled, InProgress, Completed, Cancelled }

public enum SigningMethod { InPerson, eSign, Hybrid, Mail }

// Stage 12 — Funding
public enum FundingStatus
{
    Pending,
    WireInstructionsSent,
    FundsReceived,
    GoodFundsConfirmed,  // Critical gate — disbursement can now proceed
    Voided
}

// Stage 13 — Recording
public enum RecordingStatus
{
    Pending,
    Submitted,
    PendingCounty,
    Recorded,            // Confirmed recorded — triggers disbursement for Branch B/C
    Rejected,
    Resubmitted
}

/// <summary>
/// Closing model branch — mandated by state law.
/// A: NY/table-funded (disburse then record), B: Escrow (record then disburse),
/// C: NC statutory (record strictly before ANY disbursement).
/// </summary>
public enum ClosingBranch { BranchA_NYStyle, BranchB_EscrowState, BranchC_NcStatutory }

// Stage 14 — Disbursement
public enum DisbursementStatus { Pending, Authorized, Processing, Completed, Voided }

public enum DisbursementPayeeType
{
    Seller,
    ExistingLender,     // Payoff of existing mortgage
    NewLender,
    TitleCompany,
    Attorney,
    Buyer,
    Government,         // Transfer taxes, recording fees
    Other
}

public enum DisbursementMethod { Wire, Check, ACH, CashierCheck }

// Stage 15 — Settlement
public enum SettlementStatus { Draft, Balanced, Reconciled, Final }

// Stage 16 — Policy
public enum PolicyStatus
{
    Pending,
    ReadyToIssue,       // Both gates met: recording confirmed + B-I satisfied
    Issued,
    Voided
}

public enum PolicyType { OwnersPolicy, LoanPolicy, Simultaneous }

// Stage 17 — Delivery
public enum DeliveryStatus { Pending, Shipped, InTransit, Delivered, Failed }

// Stage 18 — Reconciliation & Closure
public enum FileReconciliationStatus { InProgress, PendingApproval, Closed, Archived }
