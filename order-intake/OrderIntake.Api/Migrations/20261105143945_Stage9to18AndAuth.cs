using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrderIntake.Api.Migrations
{
    /// <inheritdoc />
    public partial class Stage9to18AndAuth : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AppUsers",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PublicId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Username = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    FirstName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    LastName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Email = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Roles = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    BranchCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    LastLoginAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RefreshToken = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RefreshTokenExpiresAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DeliveryOrders",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderId = table.Column<long>(type: "bigint", nullable: false),
                    DeliveryOrderNumber = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RecipientName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RecipientType = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RecipientEmail = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RecipientPhone = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AddressLine1 = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    City = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    State = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ZipCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DeliveryMethod = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Carrier = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TrackingNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ServiceLevel = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ShippedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeliveredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeliveryConfirmation = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ElectronicPackageUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    EmailSentAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PortalAccessedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeliveryOrders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DeliveryOrders_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DisbursementRecords",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderId = table.Column<long>(type: "bigint", nullable: false),
                    DisbursementNumber = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PayeeName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PayeeType = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(19,4)", nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Method = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    BankName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RoutingNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AccountNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CheckNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    WimsOutgoingId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    WireConfirmedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CertifiDVerificationId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PaymentInstructionsVerified = table.Column<bool>(type: "bit", nullable: false),
                    AuthorizedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AuthorizedByUserId = table.Column<long>(type: "bigint", nullable: true),
                    DisbursedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DisbursementRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DisbursementRecords_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DocumentPackages",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderId = table.Column<long>(type: "bigint", nullable: false),
                    PackageNumber = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PackageType = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RecipientName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RecipientEmail = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DeliveryMethod = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SentAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AcknowledgedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentPackages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DocumentPackages_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FileReconciliations",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderId = table.Column<long>(type: "bigint", nullable: false),
                    ReconciliationNumber = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RecordingConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    AllDisbursementsComplete = table.Column<bool>(type: "bit", nullable: false),
                    SettlementBalanced = table.Column<bool>(type: "bit", nullable: false),
                    PremiumRemitted = table.Column<bool>(type: "bit", nullable: false),
                    PolicyIssued = table.Column<bool>(type: "bit", nullable: false),
                    DocumentsDelivered = table.Column<bool>(type: "bit", nullable: false),
                    TrustAccountBalance = table.Column<decimal>(type: "decimal(19,4)", nullable: false),
                    TrustAccountClear = table.Column<bool>(type: "bit", nullable: false),
                    TotalRevenue = table.Column<decimal>(type: "decimal(19,4)", nullable: true),
                    TotalDisbursements = table.Column<decimal>(type: "decimal(19,4)", nullable: true),
                    NetSettlementAmount = table.Column<decimal>(type: "decimal(19,4)", nullable: true),
                    RetentionYears = table.Column<int>(type: "int", nullable: false),
                    RetentionExpiresOn = table.Column<DateOnly>(type: "date", nullable: true),
                    ClosedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ClosedByUserId = table.Column<long>(type: "bigint", nullable: true),
                    ClosureNotes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FileReconciliations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FileReconciliations_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FundingRecords",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderId = table.Column<long>(type: "bigint", nullable: false),
                    FundingNumber = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    LenderName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LoanAmount = table.Column<decimal>(type: "decimal(19,4)", nullable: true),
                    LenderBankName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LenderRoutingNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LenderAccountNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AmountReceived = table.Column<decimal>(type: "decimal(19,4)", nullable: true),
                    ReceivedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    WimsReferenceId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    GoodFundsConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    GoodFundsConfirmedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ConfirmedByUserId = table.Column<long>(type: "bigint", nullable: true),
                    CertifiDVerificationId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PaymentInstructionsVerified = table.Column<bool>(type: "bit", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FundingRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FundingRecords_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PricingQuotes",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderId = table.Column<long>(type: "bigint", nullable: false),
                    QuoteNumber = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    OwnersPremium = table.Column<decimal>(type: "decimal(19,4)", nullable: true),
                    LendersPremium = table.Column<decimal>(type: "decimal(19,4)", nullable: true),
                    SimultaneousIssueDiscount = table.Column<decimal>(type: "decimal(19,4)", nullable: true),
                    TitleSearchFee = table.Column<decimal>(type: "decimal(19,4)", nullable: true),
                    ExaminationFee = table.Column<decimal>(type: "decimal(19,4)", nullable: true),
                    ClosingFee = table.Column<decimal>(type: "decimal(19,4)", nullable: true),
                    SettlementFee = table.Column<decimal>(type: "decimal(19,4)", nullable: true),
                    RecordingFees = table.Column<decimal>(type: "decimal(19,4)", nullable: true),
                    TransferTaxes = table.Column<decimal>(type: "decimal(19,4)", nullable: true),
                    EndorsementFees = table.Column<decimal>(type: "decimal(19,4)", nullable: true),
                    WireTransferFee = table.Column<decimal>(type: "decimal(19,4)", nullable: true),
                    CourierFee = table.Column<decimal>(type: "decimal(19,4)", nullable: true),
                    TotalAmount = table.Column<decimal>(type: "decimal(19,4)", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PremiumSource = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PapiResponseJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ApprovedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ApprovedByUserId = table.Column<long>(type: "bigint", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PricingQuotes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PricingQuotes_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RecordingOrders",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderId = table.Column<long>(type: "bigint", nullable: false),
                    RecordingNumber = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ClosingBranch = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CountyName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    StateCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SubmittedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RecordedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    InstrumentNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    BookAndPage = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CscSubmissionId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CscStatus = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CscRejectionReason = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ResubmissionCount = table.Column<int>(type: "int", nullable: false),
                    UccFilingRequired = table.Column<bool>(type: "bit", nullable: false),
                    UccFilingNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UccFiledAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecordingOrders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RecordingOrders_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SettlementStatements",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderId = table.Column<long>(type: "bigint", nullable: false),
                    StatementNumber = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PurchasePrice = table.Column<decimal>(type: "decimal(19,4)", nullable: false),
                    LoanProceeds = table.Column<decimal>(type: "decimal(19,4)", nullable: false),
                    EarnestMoneyDeposit = table.Column<decimal>(type: "decimal(19,4)", nullable: false),
                    SellerCredits = table.Column<decimal>(type: "decimal(19,4)", nullable: false),
                    OtherCredits = table.Column<decimal>(type: "decimal(19,4)", nullable: false),
                    TotalSources = table.Column<decimal>(type: "decimal(19,4)", nullable: false),
                    PayoffToExistingLender = table.Column<decimal>(type: "decimal(19,4)", nullable: false),
                    NetProceedsToSeller = table.Column<decimal>(type: "decimal(19,4)", nullable: false),
                    TitleInsurancePremium = table.Column<decimal>(type: "decimal(19,4)", nullable: false),
                    RecordingFees = table.Column<decimal>(type: "decimal(19,4)", nullable: false),
                    TransferTaxes = table.Column<decimal>(type: "decimal(19,4)", nullable: false),
                    ClosingCosts = table.Column<decimal>(type: "decimal(19,4)", nullable: false),
                    OtherDisbursements = table.Column<decimal>(type: "decimal(19,4)", nullable: false),
                    TotalUses = table.Column<decimal>(type: "decimal(19,4)", nullable: false),
                    BalanceDifference = table.Column<decimal>(type: "decimal(19,4)", nullable: false),
                    IsBalanced = table.Column<bool>(type: "bit", nullable: false),
                    TitleSystemReconciled = table.Column<bool>(type: "bit", nullable: false),
                    EscrowLedgerReconciled = table.Column<bool>(type: "bit", nullable: false),
                    LenderCdReconciled = table.Column<bool>(type: "bit", nullable: false),
                    ThreeWayReconciliationComplete = table.Column<bool>(type: "bit", nullable: false),
                    ReconciledAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReconciledByUserId = table.Column<long>(type: "bigint", nullable: true),
                    PremiumRemitted = table.Column<decimal>(type: "decimal(19,4)", nullable: true),
                    PremiumRemittedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PapiSettlementId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SettlementStatements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SettlementStatements_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SigningAppointments",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderId = table.Column<long>(type: "bigint", nullable: false),
                    AppointmentNumber = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Method = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ScheduledAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Location = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RemoteChoiceSessionId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RemoteChoiceStatus = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SignedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NotaryName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NotaryCommissionNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SigningAppointments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SigningAppointments_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TitlePolicies",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderId = table.Column<long>(type: "bigint", nullable: false),
                    PolicyNumber = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PolicyType = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    InsuredAmount = table.Column<decimal>(type: "decimal(19,4)", nullable: false),
                    InsuredName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LegalDescription = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PolicyForm = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SettlementDate = table.Column<DateOnly>(type: "date", nullable: true),
                    BiRequirementsSatisfiedDate = table.Column<DateOnly>(type: "date", nullable: true),
                    IssuanceDeadline = table.Column<DateOnly>(type: "date", nullable: true),
                    StewartConnectJacketId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    StewartConnectStatus = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IssuedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IssuedByUserId = table.Column<long>(type: "bigint", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TitlePolicies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TitlePolicies_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DeliveryItems",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DeliveryOrderId = table.Column<long>(type: "bigint", nullable: false),
                    DocumentType = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DocumentName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsIncluded = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeliveryItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DeliveryItems_DeliveryOrders_DeliveryOrderId",
                        column: x => x.DeliveryOrderId,
                        principalTable: "DeliveryOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DocumentPackageItems",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DocumentPackageId = table.Column<long>(type: "bigint", nullable: false),
                    DocumentType = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DocumentName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    StoragePath = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false),
                    IsIncluded = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentPackageItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DocumentPackageItems_DocumentPackages_DocumentPackageId",
                        column: x => x.DocumentPackageId,
                        principalTable: "DocumentPackages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PricingFeeItems",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PricingQuoteId = table.Column<long>(type: "bigint", nullable: false),
                    FeeCode = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    FeeDescription = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Category = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(19,4)", nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsPaidByBuyer = table.Column<bool>(type: "bit", nullable: false),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PricingFeeItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PricingFeeItems_PricingQuotes_PricingQuoteId",
                        column: x => x.PricingQuoteId,
                        principalTable: "PricingQuotes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SigningDocuments",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SigningAppointmentId = table.Column<long>(type: "bigint", nullable: false),
                    DocumentType = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DocumentName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false),
                    IsSigned = table.Column<bool>(type: "bit", nullable: false),
                    SignedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SignedByName = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SigningDocuments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SigningDocuments_SigningAppointments_SigningAppointmentId",
                        column: x => x.SigningAppointmentId,
                        principalTable: "SigningAppointments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PolicyEndorsements",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TitlePolicyId = table.Column<long>(type: "bigint", nullable: false),
                    EndorsementCode = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    EndorsementName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Premium = table.Column<decimal>(type: "decimal(19,4)", nullable: false),
                    IsAttached = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PolicyEndorsements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PolicyEndorsements_TitlePolicies_TitlePolicyId",
                        column: x => x.TitlePolicyId,
                        principalTable: "TitlePolicies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AppUsers_Email",
                table: "AppUsers",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AppUsers_PublicId",
                table: "AppUsers",
                column: "PublicId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AppUsers_Username",
                table: "AppUsers",
                column: "Username",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryItems_DeliveryOrderId",
                table: "DeliveryItems",
                column: "DeliveryOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryOrders_DeliveryOrderNumber",
                table: "DeliveryOrders",
                column: "DeliveryOrderNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryOrders_OrderId",
                table: "DeliveryOrders",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_DisbursementRecords_DisbursementNumber",
                table: "DisbursementRecords",
                column: "DisbursementNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DisbursementRecords_OrderId",
                table: "DisbursementRecords",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentPackageItems_DocumentPackageId",
                table: "DocumentPackageItems",
                column: "DocumentPackageId");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentPackages_OrderId",
                table: "DocumentPackages",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentPackages_PackageNumber",
                table: "DocumentPackages",
                column: "PackageNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FileReconciliations_OrderId",
                table: "FileReconciliations",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_FileReconciliations_ReconciliationNumber",
                table: "FileReconciliations",
                column: "ReconciliationNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FundingRecords_FundingNumber",
                table: "FundingRecords",
                column: "FundingNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FundingRecords_OrderId",
                table: "FundingRecords",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_PolicyEndorsements_TitlePolicyId",
                table: "PolicyEndorsements",
                column: "TitlePolicyId");

            migrationBuilder.CreateIndex(
                name: "IX_PricingFeeItems_PricingQuoteId",
                table: "PricingFeeItems",
                column: "PricingQuoteId");

            migrationBuilder.CreateIndex(
                name: "IX_PricingQuotes_OrderId",
                table: "PricingQuotes",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_PricingQuotes_QuoteNumber",
                table: "PricingQuotes",
                column: "QuoteNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RecordingOrders_OrderId",
                table: "RecordingOrders",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_RecordingOrders_RecordingNumber",
                table: "RecordingOrders",
                column: "RecordingNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SettlementStatements_OrderId",
                table: "SettlementStatements",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_SettlementStatements_StatementNumber",
                table: "SettlementStatements",
                column: "StatementNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SigningAppointments_AppointmentNumber",
                table: "SigningAppointments",
                column: "AppointmentNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SigningAppointments_OrderId",
                table: "SigningAppointments",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_SigningDocuments_SigningAppointmentId",
                table: "SigningDocuments",
                column: "SigningAppointmentId");

            migrationBuilder.CreateIndex(
                name: "IX_TitlePolicies_OrderId",
                table: "TitlePolicies",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_TitlePolicies_PolicyNumber",
                table: "TitlePolicies",
                column: "PolicyNumber",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppUsers");

            migrationBuilder.DropTable(
                name: "DeliveryItems");

            migrationBuilder.DropTable(
                name: "DisbursementRecords");

            migrationBuilder.DropTable(
                name: "DocumentPackageItems");

            migrationBuilder.DropTable(
                name: "FileReconciliations");

            migrationBuilder.DropTable(
                name: "FundingRecords");

            migrationBuilder.DropTable(
                name: "PolicyEndorsements");

            migrationBuilder.DropTable(
                name: "PricingFeeItems");

            migrationBuilder.DropTable(
                name: "RecordingOrders");

            migrationBuilder.DropTable(
                name: "SettlementStatements");

            migrationBuilder.DropTable(
                name: "SigningDocuments");

            migrationBuilder.DropTable(
                name: "DeliveryOrders");

            migrationBuilder.DropTable(
                name: "DocumentPackages");

            migrationBuilder.DropTable(
                name: "TitlePolicies");

            migrationBuilder.DropTable(
                name: "PricingQuotes");

            migrationBuilder.DropTable(
                name: "SigningAppointments");
        }
    }
}
