using Microsoft.EntityFrameworkCore;
using OrderIntake.Api.Models;

namespace OrderIntake.Api.Data;

/// <summary>
/// Main Entity Framework Core DbContext for the NCS TPS application.
/// Covers all 18 stages of the transaction lifecycle plus auth.
///
/// Schema organization follows NCS TPS stages:
///   - Core: Order, Party, Property, Loan
///   - Stage 4:  ComplianceScreening
///   - Stage 5:  TitleSearch / SearchDocument
///   - Stage 6:  TitleExamination / TitleFinding
///   - Stage 7:  TitleCommitment / CommitmentScheduleBItem
///   - Stage 8P: PricingQuote / PricingFeeItem
///   - Stage 9:  UnderwritingReview / UnderwritingRequirement
///   - Stage 10: DocumentPackage / DocumentPackageItem
///   - Stage 11: SigningAppointment / SigningDocument
///   - Stage 12: FundingRecord
///   - Stage 13: RecordingOrder
///   - Stage 14: DisbursementRecord
///   - Stage 15: SettlementStatement
///   - Stage 16: TitlePolicy / PolicyEndorsement
///   - Stage 17: DeliveryOrder / DeliveryItem
///   - Stage 18: FileReconciliation
///   - Auth:     AppUser
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    // ── Auth ──────────────────────────────────────────────────────────────
    public DbSet<AppUser> AppUsers => Set<AppUser>();

    // ── Core order entities (Stages 1-3) ──────────────────────────────────
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Party> Parties => Set<Party>();
    public DbSet<Property> Properties => Set<Property>();
    public DbSet<OrderParty> OrderParties => Set<OrderParty>();
    public DbSet<OrderProperty> OrderProperties => Set<OrderProperty>();
    public DbSet<OrderLoan> OrderLoans => Set<OrderLoan>();
    public DbSet<OrderStatusHistory> OrderStatusHistory => Set<OrderStatusHistory>();

    // Stage 4 — Compliance & Identity Screening
    public DbSet<ComplianceScreening> ComplianceScreenings => Set<ComplianceScreening>();

    // Stage 5 — Title Search / UCC Search
    public DbSet<TitleSearch> TitleSearches => Set<TitleSearch>();
    public DbSet<SearchDocument> SearchDocuments => Set<SearchDocument>();

    // Stage 6 — Examination, Vesting & Findings
    public DbSet<TitleExamination> TitleExaminations => Set<TitleExamination>();
    public DbSet<TitleFinding> TitleFindings => Set<TitleFinding>();

    // Stage 7 — Pro Forma / Commitment Preparation
    public DbSet<TitleCommitment> TitleCommitments => Set<TitleCommitment>();
    public DbSet<CommitmentScheduleBItem> CommitmentScheduleBItems => Set<CommitmentScheduleBItem>();

    // Stage 8 (Pricing) — Pricing, Premiums, Fees & Invoice
    public DbSet<PricingQuote> PricingQuotes => Set<PricingQuote>();
    public DbSet<PricingFeeItem> PricingFeeItems => Set<PricingFeeItem>();

    // Stage 9 — Underwriting Review & Approval
    public DbSet<UnderwritingReview> UnderwritingReviews => Set<UnderwritingReview>();
    public DbSet<UnderwritingRequirement> UnderwritingRequirements => Set<UnderwritingRequirement>();

    // Stage 10 — Attorney/Client Document Exchange
    public DbSet<DocumentPackage> DocumentPackages => Set<DocumentPackage>();
    public DbSet<DocumentPackageItem> DocumentPackageItems => Set<DocumentPackageItem>();

    // Stage 11 — Signing & Document Execution
    public DbSet<SigningAppointment> SigningAppointments => Set<SigningAppointment>();
    public DbSet<SigningDocument> SigningDocuments => Set<SigningDocument>();

    // Stage 12 — Funding & Incoming Receipts
    public DbSet<FundingRecord> FundingRecords => Set<FundingRecord>();

    // Stage 13 — Recording / UCC Filing
    public DbSet<RecordingOrder> RecordingOrders => Set<RecordingOrder>();

    // Stage 14 — Disbursement
    public DbSet<DisbursementRecord> DisbursementRecords => Set<DisbursementRecord>();

    // Stage 15 — Settlement & Revenue Capture
    public DbSet<SettlementStatement> SettlementStatements => Set<SettlementStatement>();

    // Stage 16 — Final Policy, Jacket & Endorsements
    public DbSet<TitlePolicy> TitlePolicies => Set<TitlePolicy>();
    public DbSet<PolicyEndorsement> PolicyEndorsements => Set<PolicyEndorsement>();

    // Stage 17 — Final Delivery
    public DbSet<DeliveryOrder> DeliveryOrders => Set<DeliveryOrder>();
    public DbSet<DeliveryItem> DeliveryItems => Set<DeliveryItem>();

    // Stage 18 — Reconciliation, Accounting & File Closure
    public DbSet<FileReconciliation> FileReconciliations => Set<FileReconciliation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>(e =>
        {
            e.HasKey(o => o.Id);
            e.HasIndex(o => o.PublicId).IsUnique();
            e.HasIndex(o => o.OrderNumber).IsUnique();
            e.Property(o => o.TransactionType).HasConversion<string>();
            e.Property(o => o.Status).HasConversion<string>();
            e.Property(o => o.PurchasePrice).HasColumnType("decimal(18,2)");
        });

        modelBuilder.Entity<Party>(e =>
        {
            e.HasKey(p => p.Id);
            e.HasIndex(p => p.PublicId).IsUnique();
            e.Property(p => p.PartyType).HasConversion<string>();
        });

        modelBuilder.Entity<Property>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.PropertyType).HasConversion<string>();
        });

        modelBuilder.Entity<OrderParty>(e =>
        {
            e.HasKey(op => op.Id);
            e.Property(op => op.Role).HasConversion<string>();
            e.HasOne(op => op.Order).WithMany(o => o.OrderParties).HasForeignKey(op => op.OrderId);
            e.HasOne(op => op.Party).WithMany(p => p.OrderParties).HasForeignKey(op => op.PartyId);
        });

        modelBuilder.Entity<OrderProperty>(e =>
        {
            e.HasKey(op => op.Id);
            e.HasOne(op => op.Order).WithMany(o => o.OrderProperties).HasForeignKey(op => op.OrderId);
            e.HasOne(op => op.Property).WithMany(p => p.OrderProperties).HasForeignKey(op => op.PropertyId);
        });

        modelBuilder.Entity<OrderLoan>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.LoanAmount).HasColumnType("decimal(18,2)");
            e.Property(l => l.LoanType).HasConversion<string>();
            e.Property(l => l.LienPosition).HasConversion<string>();
            e.HasOne(l => l.Order).WithMany(o => o.OrderLoans).HasForeignKey(l => l.OrderId);
            e.HasOne(l => l.LenderParty).WithMany().HasForeignKey(l => l.LenderPartyId).IsRequired(false);
        });

        modelBuilder.Entity<OrderStatusHistory>(e =>
        {
            e.HasKey(h => h.Id);
            e.Property(h => h.Status).HasConversion<string>();
            e.Property(h => h.FromStatus).HasConversion<string>();
        });

        // Stage 4 — Compliance Screenings
        modelBuilder.Entity<ComplianceScreening>(e =>
        {
            e.HasKey(s => s.Id);
            e.Property(s => s.ScreeningType).HasConversion<string>();
            e.Property(s => s.Status).HasConversion<string>();
            e.HasOne(s => s.Order).WithMany().HasForeignKey(s => s.OrderId);
            e.HasOne(s => s.Party).WithMany().HasForeignKey(s => s.PartyId);
        });

        // Stage 5 — Title Searches
        modelBuilder.Entity<TitleSearch>(e =>
        {
            e.HasKey(s => s.Id);
            e.Property(s => s.SearchType).HasConversion<string>();
            e.Property(s => s.Status).HasConversion<string>();
            e.HasOne(s => s.Order).WithMany().HasForeignKey(s => s.OrderId);
        });

        modelBuilder.Entity<SearchDocument>(e =>
        {
            e.HasKey(d => d.Id);
            e.HasOne(d => d.TitleSearch).WithMany(s => s.Documents).HasForeignKey(d => d.TitleSearchId);
        });

        // Stage 6 — Title Examination
        modelBuilder.Entity<TitleExamination>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Status).HasConversion<string>();
            e.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId);
        });

        modelBuilder.Entity<TitleFinding>(e =>
        {
            e.HasKey(f => f.Id);
            e.Property(f => f.FindingType).HasConversion<string>();
            e.Property(f => f.Priority).HasConversion<string>();
            e.Property(f => f.Status).HasConversion<string>();
            e.Property(f => f.Amount).HasColumnType("decimal(18,2)");
            e.HasOne(f => f.Examination).WithMany(x => x.Findings).HasForeignKey(f => f.ExaminationId);
        });

        // Stage 7 — Title Commitment
        modelBuilder.Entity<TitleCommitment>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.Status).HasConversion<string>();
            e.Property(c => c.InsuredAmount).HasColumnType("decimal(18,2)");
            e.HasOne(c => c.Order).WithMany().HasForeignKey(c => c.OrderId);
        });

        modelBuilder.Entity<CommitmentScheduleBItem>(e =>
        {
            e.HasKey(i => i.Id);
            e.Property(i => i.Type).HasConversion<string>();
            e.Property(i => i.Status).HasConversion<string>();
            e.HasOne(i => i.Commitment).WithMany(c => c.ScheduleBItems).HasForeignKey(i => i.CommitmentId);
        });

        // Stage 8 — Underwriting
        modelBuilder.Entity<UnderwritingReview>(e =>
        {
            e.HasKey(r => r.Id);
            e.Property(r => r.Status).HasConversion<string>();
            e.Property(r => r.LiabilityAmount).HasColumnType("decimal(18,2)");
            e.HasOne(r => r.Order).WithMany().HasForeignKey(r => r.OrderId);
        });

        modelBuilder.Entity<UnderwritingRequirement>(e =>
        {
            e.HasKey(r => r.Id);
            e.Property(r => r.Status).HasConversion<string>();
            e.HasOne(r => r.Review).WithMany(rv => rv.Requirements).HasForeignKey(r => r.ReviewId);
        });

        // ── Auth ──────────────────────────────────────────────────────────
        modelBuilder.Entity<AppUser>(e =>
        {
            e.HasKey(u => u.Id);
            e.HasIndex(u => u.PublicId).IsUnique();
            e.HasIndex(u => u.Username).IsUnique();
            e.HasIndex(u => u.Email).IsUnique();
        });

        // ── Stage 8 (Pricing) ─────────────────────────────────────────────
        modelBuilder.Entity<PricingQuote>(e =>
        {
            e.HasKey(p => p.Id);
            e.HasIndex(p => p.QuoteNumber).IsUnique();
            e.Property(p => p.Status).HasConversion<string>();
            e.Property(p => p.OwnersPremium).HasColumnType("decimal(19,4)");
            e.Property(p => p.LendersPremium).HasColumnType("decimal(19,4)");
            e.Property(p => p.SimultaneousIssueDiscount).HasColumnType("decimal(19,4)");
            e.Property(p => p.TitleSearchFee).HasColumnType("decimal(19,4)");
            e.Property(p => p.ExaminationFee).HasColumnType("decimal(19,4)");
            e.Property(p => p.ClosingFee).HasColumnType("decimal(19,4)");
            e.Property(p => p.SettlementFee).HasColumnType("decimal(19,4)");
            e.Property(p => p.RecordingFees).HasColumnType("decimal(19,4)");
            e.Property(p => p.TransferTaxes).HasColumnType("decimal(19,4)");
            e.Property(p => p.EndorsementFees).HasColumnType("decimal(19,4)");
            e.Property(p => p.WireTransferFee).HasColumnType("decimal(19,4)");
            e.Property(p => p.CourierFee).HasColumnType("decimal(19,4)");
            e.Property(p => p.TotalAmount).HasColumnType("decimal(19,4)");
            e.HasOne(p => p.Order).WithMany().HasForeignKey(p => p.OrderId);
        });

        modelBuilder.Entity<PricingFeeItem>(e =>
        {
            e.HasKey(f => f.Id);
            e.Property(f => f.Category).HasConversion<string>();
            e.Property(f => f.Amount).HasColumnType("decimal(19,4)");
            e.HasOne(f => f.PricingQuote).WithMany(p => p.FeeItems).HasForeignKey(f => f.PricingQuoteId);
        });

        // ── Stage 10 — Document Exchange ──────────────────────────────────
        modelBuilder.Entity<DocumentPackage>(e =>
        {
            e.HasKey(d => d.Id);
            e.HasIndex(d => d.PackageNumber).IsUnique();
            e.Property(d => d.Status).HasConversion<string>();
            e.Property(d => d.PackageType).HasConversion<string>();
            e.Property(d => d.DeliveryMethod).HasConversion<string>();
            e.HasOne(d => d.Order).WithMany().HasForeignKey(d => d.OrderId);
        });

        modelBuilder.Entity<DocumentPackageItem>(e =>
        {
            e.HasKey(i => i.Id);
            e.HasOne(i => i.DocumentPackage).WithMany(p => p.Items).HasForeignKey(i => i.DocumentPackageId);
        });

        // ── Stage 11 — Signing ────────────────────────────────────────────
        modelBuilder.Entity<SigningAppointment>(e =>
        {
            e.HasKey(s => s.Id);
            e.HasIndex(s => s.AppointmentNumber).IsUnique();
            e.Property(s => s.Status).HasConversion<string>();
            e.Property(s => s.Method).HasConversion<string>();
            e.HasOne(s => s.Order).WithMany().HasForeignKey(s => s.OrderId);
        });

        modelBuilder.Entity<SigningDocument>(e =>
        {
            e.HasKey(d => d.Id);
            e.HasOne(d => d.SigningAppointment).WithMany(s => s.Documents).HasForeignKey(d => d.SigningAppointmentId);
        });

        // ── Stage 12 — Funding ────────────────────────────────────────────
        modelBuilder.Entity<FundingRecord>(e =>
        {
            e.HasKey(f => f.Id);
            e.HasIndex(f => f.FundingNumber).IsUnique();
            e.Property(f => f.Status).HasConversion<string>();
            e.Property(f => f.LoanAmount).HasColumnType("decimal(19,4)");
            e.Property(f => f.AmountReceived).HasColumnType("decimal(19,4)");
            e.HasOne(f => f.Order).WithMany().HasForeignKey(f => f.OrderId);
        });

        // ── Stage 13 — Recording ──────────────────────────────────────────
        modelBuilder.Entity<RecordingOrder>(e =>
        {
            e.HasKey(r => r.Id);
            e.HasIndex(r => r.RecordingNumber).IsUnique();
            e.Property(r => r.Status).HasConversion<string>();
            e.Property(r => r.ClosingBranch).HasConversion<string>();
            e.HasOne(r => r.Order).WithMany().HasForeignKey(r => r.OrderId);
        });

        // ── Stage 14 — Disbursement ───────────────────────────────────────
        modelBuilder.Entity<DisbursementRecord>(e =>
        {
            e.HasKey(d => d.Id);
            e.HasIndex(d => d.DisbursementNumber).IsUnique();
            e.Property(d => d.Status).HasConversion<string>();
            e.Property(d => d.PayeeType).HasConversion<string>();
            e.Property(d => d.Method).HasConversion<string>();
            e.Property(d => d.Amount).HasColumnType("decimal(19,4)");
            e.HasOne(d => d.Order).WithMany().HasForeignKey(d => d.OrderId);
        });

        // ── Stage 15 — Settlement ─────────────────────────────────────────
        modelBuilder.Entity<SettlementStatement>(e =>
        {
            e.HasKey(s => s.Id);
            e.HasIndex(s => s.StatementNumber).IsUnique();
            e.Property(s => s.Status).HasConversion<string>();
            e.Property(s => s.PurchasePrice).HasColumnType("decimal(19,4)");
            e.Property(s => s.LoanProceeds).HasColumnType("decimal(19,4)");
            e.Property(s => s.EarnestMoneyDeposit).HasColumnType("decimal(19,4)");
            e.Property(s => s.SellerCredits).HasColumnType("decimal(19,4)");
            e.Property(s => s.OtherCredits).HasColumnType("decimal(19,4)");
            e.Property(s => s.TotalSources).HasColumnType("decimal(19,4)");
            e.Property(s => s.PayoffToExistingLender).HasColumnType("decimal(19,4)");
            e.Property(s => s.NetProceedsToSeller).HasColumnType("decimal(19,4)");
            e.Property(s => s.TitleInsurancePremium).HasColumnType("decimal(19,4)");
            e.Property(s => s.RecordingFees).HasColumnType("decimal(19,4)");
            e.Property(s => s.TransferTaxes).HasColumnType("decimal(19,4)");
            e.Property(s => s.ClosingCosts).HasColumnType("decimal(19,4)");
            e.Property(s => s.OtherDisbursements).HasColumnType("decimal(19,4)");
            e.Property(s => s.TotalUses).HasColumnType("decimal(19,4)");
            e.Property(s => s.BalanceDifference).HasColumnType("decimal(19,4)");
            e.Property(s => s.PremiumRemitted).HasColumnType("decimal(19,4)");
            e.HasOne(s => s.Order).WithMany().HasForeignKey(s => s.OrderId);
        });

        // ── Stage 16 — Policy ─────────────────────────────────────────────
        modelBuilder.Entity<TitlePolicy>(e =>
        {
            e.HasKey(p => p.Id);
            e.HasIndex(p => p.PolicyNumber).IsUnique();
            e.Property(p => p.Status).HasConversion<string>();
            e.Property(p => p.PolicyType).HasConversion<string>();
            e.Property(p => p.InsuredAmount).HasColumnType("decimal(19,4)");
            e.HasOne(p => p.Order).WithMany().HasForeignKey(p => p.OrderId);
        });

        modelBuilder.Entity<PolicyEndorsement>(e =>
        {
            e.HasKey(pe => pe.Id);
            e.Property(pe => pe.Premium).HasColumnType("decimal(19,4)");
            e.HasOne(pe => pe.TitlePolicy).WithMany(p => p.Endorsements).HasForeignKey(pe => pe.TitlePolicyId);
        });

        // ── Stage 17 — Delivery ───────────────────────────────────────────
        modelBuilder.Entity<DeliveryOrder>(e =>
        {
            e.HasKey(d => d.Id);
            e.HasIndex(d => d.DeliveryOrderNumber).IsUnique();
            e.Property(d => d.Status).HasConversion<string>();
            e.Property(d => d.DeliveryMethod).HasConversion<string>();
            e.HasOne(d => d.Order).WithMany().HasForeignKey(d => d.OrderId);
        });

        modelBuilder.Entity<DeliveryItem>(e =>
        {
            e.HasKey(i => i.Id);
            e.HasOne(i => i.DeliveryOrder).WithMany(d => d.Items).HasForeignKey(i => i.DeliveryOrderId);
        });

        // ── Stage 18 — Reconciliation ─────────────────────────────────────
        modelBuilder.Entity<FileReconciliation>(e =>
        {
            e.HasKey(r => r.Id);
            e.HasIndex(r => r.ReconciliationNumber).IsUnique();
            e.Property(r => r.Status).HasConversion<string>();
            e.Property(r => r.TrustAccountBalance).HasColumnType("decimal(19,4)");
            e.Property(r => r.TotalRevenue).HasColumnType("decimal(19,4)");
            e.Property(r => r.TotalDisbursements).HasColumnType("decimal(19,4)");
            e.Property(r => r.NetSettlementAmount).HasColumnType("decimal(19,4)");
            e.HasOne(r => r.Order).WithMany().HasForeignKey(r => r.OrderId);
        });
    }
}
