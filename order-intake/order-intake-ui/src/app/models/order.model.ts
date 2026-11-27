export type TransactionType = 'Purchase' | 'Refinance';

// Matches backend OrderStatus enum exactly
export type OrderStatus =
  | 'Draft' | 'Opened' | 'PartiesAdded' | 'PropertyAdded' | 'ReadyForTitleSearch'
  | 'ScreeningInProgress' | 'ScreeningComplete'
  | 'TitleSearchOrdered' | 'TitleSearchComplete'
  | 'ExaminationInProgress' | 'ExaminationComplete'
  | 'CommitmentDraft' | 'CommitmentIssued'
  | 'PricingDraft' | 'PricingApproved'
  | 'UnderwritingInProgress' | 'UnderwritingApproved'
  | 'DocumentsExchanged'
  | 'SigningScheduled' | 'SigningComplete'
  | 'FundingPending' | 'FundingConfirmed'
  | 'RecordingSubmitted' | 'RecordingConfirmed'
  | 'DisbursementInProgress' | 'DisbursementComplete'
  | 'SettlementReconciled'
  | 'PolicyIssued'
  | 'DocumentsDelivered'
  | 'FileClosed' | 'FileArchived'
  | 'Cancelled' | 'OnHold';

export type ScreeningType = 'OFAC' | 'AML' | 'Identity' | 'BankVerification';
export type ScreeningStatus = 'Pending' | 'Passed' | 'Failed' | 'ManualReview';
export type SearchType = 'FullTitle' | 'BringDown' | 'UCC' | 'Tax' | 'Judgment';
export type SearchStatus = 'Ordered' | 'InProgress' | 'Received' | 'Complete';
export type FindingType = 'MortgageLien' | 'TaxLien' | 'MechanicsLien' | 'JudgmentLien' | 'Easement' | 'CovenantRestriction' | 'BoundaryIssue' | 'OwnershipGap' | 'UCC' | 'Other';
export type FindingStatus = 'Open' | 'Resolved' | 'WaivedByBuyer' | 'ScheduledAsException';
export type FindingPriority = 'RequiresToCure' | 'ScheduleBII' | 'Informational';
export type ExaminationStatus = 'InProgress' | 'Complete' | 'RequiresUnderwriting';

export interface ComplianceScreening {
  id: number;
  partyId: number;
  partyName?: string;
  screeningType: ScreeningType;
  status: ScreeningStatus;
  resultDetail?: string;
  reviewNotes?: string;
  reviewedBy?: string;
  screenedBySystem?: string;
  screenedAtUtc?: string;
  reviewedAtUtc?: string;
}

export interface TitleSearch {
  id: number;
  searchType: SearchType;
  status: SearchStatus;
  searchProvider?: string;
  searchReferenceNumber?: string;
  notes?: string;
  orderedAtUtc: string;
  receivedAtUtc?: string;
  completedAtUtc?: string;
  documentCount: number;
  documents: SearchDocument[];
}

export interface SearchDocument {
  id: number;
  documentType: string;
  documentDate?: string;
  grantor?: string;
  grantee?: string;
  recordedBook?: string;
  recordedPage?: string;
  instrumentNumber?: string;
  notes?: string;
}

export interface TitleExamination {
  id: number;
  status: ExaminationStatus;
  examinerName?: string;
  vestingStatement?: string;
  examinationOpinion?: string;
  notes?: string;
  examinedAtUtc?: string;
  findingCount: number;
  openFindings: number;
  findings: TitleFinding[];
}

export interface TitleFinding {
  id: number;
  findingType: FindingType;
  priority: FindingPriority;
  status: FindingStatus;
  description: string;
  holderName?: string;
  amount?: number;
  recordedReference?: string;
  recordedDate?: string;
  resolutionNotes?: string;
}

// Stage 7 — Title Commitment
export type CommitmentStatus = 'Draft' | 'PendingReview' | 'Issued' | 'Revised';
export type ScheduleBType = 'Requirement' | 'Exception';
export type ScheduleBItemStatus = 'Open' | 'InProgress' | 'Cleared' | 'Waived' | 'Exception';

export interface CommitmentScheduleBItem {
  id: number;
  type: ScheduleBType;
  itemNumber: number;
  status: ScheduleBItemStatus;
  description: string;
  titleFindingId?: number;
  resolutionNotes?: string;
  clearedAtUtc?: string;
}

export interface TitleCommitment {
  id: number;
  commitmentNumber?: string;
  status: CommitmentStatus;
  effectiveDate: string;
  insuredAmount?: number;
  proposedInsured?: string;
  vestingAfterClosing?: string;
  legalDescription?: string;
  issuedBy?: string;
  issuedAtUtc?: string;
  notes?: string;
  requirementCount: number;
  exceptionCount: number;
  openRequirements: number;
  scheduleBI: CommitmentScheduleBItem[];
  scheduleBII: CommitmentScheduleBItem[];
}

// Stage 8 — Underwriting
export type UnderwritingStatus = 'InProgress' | 'Approved' | 'ConditionalApproval' | 'Escalated';
export type UnderwritingRequirementStatus = 'Open' | 'InProgress' | 'Cleared' | 'Waived';

export interface UnderwritingRequirement {
  id: number;
  status: UnderwritingRequirementStatus;
  description: string;
  assignedTo?: string;
  dueDate?: string;
  resolutionNotes?: string;
  clearedAtUtc?: string;
}

export interface UnderwritingReview {
  id: number;
  status: UnderwritingStatus;
  underwriterName?: string;
  riskSummary?: string;
  approvalNotes?: string;
  liabilityAboveThreshold: boolean;
  liabilityAmount?: number;
  reviewedAtUtc?: string;
  approvedAtUtc?: string;
  openRequirements: number;
  totalRequirements: number;
  requirements: UnderwritingRequirement[];
}

export type PartyType = 'Individual' | 'Company' | 'LawFirm' | 'Bank' | 'TitleCompany';

export type PartyRole =
  | 'Buyer'
  | 'Seller'
  | 'Lender'
  | 'SettlementAgent'
  | 'BorrowingEntity'
  | 'TitleOfficer';

export type LoanType = 'Conventional' | 'FHA' | 'VA' | 'Commercial' | 'Bridge' | 'Construction';

export type LienPosition = 'First' | 'Second' | 'Third';

export type PropertyType =
  | 'Commercial'
  | 'Industrial'
  | 'Office'
  | 'Retail'
  | 'MultiFamily'
  | 'Land'
  | 'Mixed';

export interface OrderSummary {
  publicId: string;
  orderNumber: string;
  transactionType: TransactionType;
  state: string;
  zipCode?: string;
  purchasePrice?: number;
  estimatedClosingDate?: string;
  status: OrderStatus;
  createdAtUtc: string;
  updatedAtUtc: string;
  propertyCity?: string;
  propertyAddress?: string;
}

export interface OrderDetail extends OrderSummary {
  notes?: string;
  parties: OrderParty[];
  properties: OrderProperty[];
  loans: OrderLoan[];
  statusHistory: StatusHistoryEntry[];
}

export interface OrderParty {
  id: number;
  partyPublicId: string;
  partyName: string;
  partyType: PartyType;
  role: PartyRole;
  isPrimary: boolean;
  email?: string;
  phone?: string;
}

export interface OrderProperty {
  id: number;
  propertyId: number;
  addressLine1?: string;
  city?: string;
  state?: string;
  zipCode?: string;
  parcelNumber?: string;
  propertyType?: PropertyType;
  isPrimary: boolean;
}

export interface OrderLoan {
  id: number;
  loanSequence: number;
  lenderName?: string;
  loanAmount?: number;
  loanType?: LoanType;
  lienPosition?: LienPosition;
  loanNumber?: string;
}

export interface StatusHistoryEntry {
  status: OrderStatus;
  fromStatus?: OrderStatus;
  reason?: string;
  changedAtUtc: string;
}

export interface Party {
  publicId: string;
  partyName: string;
  partyType: PartyType;
  email?: string;
  phone?: string;
  addressLine1?: string;
  city?: string;
  state?: string;
  zipCode?: string;
  createdAtUtc: string;
}

export interface CreateOrderRequest {
  transactionType: TransactionType;
  state: string;
  zipCode?: string;
  purchasePrice?: number;
  estimatedClosingDate?: string;
  notes?: string;
}

export interface CreatePropertyRequest {
  addressLine1?: string;
  city?: string;
  state?: string;
  zipCode?: string;
  parcelNumber?: string;
  propertyType?: PropertyType;
  legalDescription?: string;
}

export interface CreateLoanRequest {
  lenderPartyId?: number;
  loanAmount?: number;
  loanType?: LoanType;
  lienPosition?: LienPosition;
  loanNumber?: string;
}

export interface OrderIntakeRequest {
  order: {
    transactionType: TransactionType;
    state: string;
    zipCode?: string;
    purchasePrice?: number;
    estimatedClosingDate?: string;
    notes?: string;
  };
  property?: {
    addressLine1?: string;
    city?: string;
    state?: string;
    zipCode?: string;
    propertyType?: PropertyType;
    parcelNumber?: string;
    legalDescription?: string;
  };
  party?: {
    partyName: string;
    partyType?: PartyType;
    role?: PartyRole;
    email?: string;
    phone?: string;
  };
  loan?: {
    lenderName?: string;
    loanAmount?: number;
    loanType?: LoanType;
    lienPosition?: LienPosition;
  };
}

export interface UpdateOrderRequest {
  state?: string;
  zipCode?: string;
  purchasePrice?: number;
  estimatedClosingDate?: string;
  notes?: string;
}

// Kept for backwards compatibility — use OrderStatus directly
export type ExtendedOrderStatus = OrderStatus;

// ── Stage 8 — Pricing ─────────────────────────────────────────────────────────
export type PricingStatus = 'Draft' | 'Submitted' | 'Approved' | 'Rejected';
export interface PricingQuote {
  id: number;
  quoteNumber: string;
  status: PricingStatus;
  ownersPremium?: number;
  lendersPremium?: number;
  simultaneousIssueDiscount?: number;
  titleSearchFee?: number;
  examinationFee?: number;
  closingFee?: number;
  settlementFee?: number;
  recordingFees?: number;
  transferTaxes?: number;
  endorsementFees?: number;
  wireTransferFee?: number;
  courierFee?: number;
  totalAmount: number;
  premiumSource: string;
  notes?: string;
  approvedAtUtc?: string;
  createdAtUtc: string;
  feeItems: PricingFeeItem[];
}
export interface PricingFeeItem {
  id: number;
  feeCode: string;
  feeDescription: string;
  category: string;
  amount: number;
  isPaidByBuyer: boolean;
}

// ── Stage 10 — Document Exchange ──────────────────────────────────────────────
export type DocExchangeStatus = 'Preparing' | 'Sent' | 'Acknowledged' | 'Complete';
export interface DocumentPackage {
  id: number;
  packageNumber: string;
  status: DocExchangeStatus;
  sentAtUtc?: string;
  acknowledgedAtUtc?: string;
  items: DocumentPackageItem[];
}
export interface DocumentPackageItem {
  id: number;
  documentName: string;
  documentType: string;
  isRequired: boolean;
  receivedAtUtc?: string;
}

// ── Stage 11 — Signing ────────────────────────────────────────────────────────
export type SigningStatus = 'Scheduled' | 'InProgress' | 'Complete' | 'Cancelled';
export interface SigningAppointment {
  id: number;
  appointmentNumber: string;
  status: SigningStatus;
  scheduledAtUtc?: string;
  location?: string;
  notaryName?: string;
  completedAtUtc?: string;
  documents: SigningDocument[];
}
export interface SigningDocument {
  id: number;
  documentName: string;
  isSigned: boolean;
  signedAtUtc?: string;
}

// ── Stage 12 — Funding ────────────────────────────────────────────────────────
export type FundingStatus = 'Pending' | 'WireReceived' | 'GoodFundsConfirmed' | 'Complete' | 'Failed';
export interface FundingRecord {
  id: number;
  fundingNumber: string;
  status: FundingStatus;
  wireAmount?: number;
  wireReceivedAtUtc?: string;
  goodFundsConfirmed: boolean;
  goodFundsConfirmedAtUtc?: string;
  fundingCompletedAtUtc?: string;
  notes?: string;
}

// ── Stage 13 — Recording ─────────────────────────────────────────────────────
export type RecordingStatus = 'Ordered' | 'Submitted' | 'Recorded' | 'Confirmed' | 'Rejected';
export type ClosingBranch = 'A' | 'B' | 'C';
export interface RecordingOrder {
  id: number;
  recordingNumber: string;
  status: RecordingStatus;
  closingBranch: ClosingBranch;
  instrumentType?: string;
  submittedAtUtc?: string;
  recordedAtUtc?: string;
  bookNumber?: string;
  pageNumber?: string;
  instrumentNumber?: string;
  confirmedAtUtc?: string;
  notes?: string;
}

// ── Stage 14 — Disbursement ───────────────────────────────────────────────────
export type DisbursementStatus = 'Pending' | 'Authorized' | 'Processing' | 'Complete' | 'Failed';
export interface DisbursementRecord {
  id: number;
  disbursementNumber: string;
  status: DisbursementStatus;
  payee?: string;
  amount?: number;
  paymentMethod?: string;
  authorizedAtUtc?: string;
  disbursedAtUtc?: string;
  confirmationNumber?: string;
}

// ── Stage 15 — Settlement ─────────────────────────────────────────────────────
export type SettlementStatus = 'Draft' | 'Balanced' | 'Reconciled' | 'Complete';
export interface SettlementStatement {
  id: number;
  statementNumber: string;
  status: SettlementStatus;
  purchasePrice: number;
  loanProceeds: number;
  earnestMoneyDeposit: number;
  sellerCredits: number;
  otherCredits: number;
  totalSources: number;
  payoffToExistingLender: number;
  netProceedsToSeller: number;
  titleInsurancePremium: number;
  recordingFees: number;
  transferTaxes: number;
  closingCosts: number;
  otherDisbursements: number;
  totalUses: number;
  balanceDifference: number;
  isBalanced: boolean;
  titleSystemReconciled: boolean;
  escrowLedgerReconciled: boolean;
  lenderCdReconciled: boolean;
  threeWayReconciliationComplete: boolean;
  reconciledAtUtc?: string;
  premiumRemitted?: number;
}

// ── Stage 16 — Policy ─────────────────────────────────────────────────────────
export type PolicyStatus = 'Pending' | 'Issued' | 'Cancelled' | 'Reissued';
export interface TitlePolicy {
  id: number;
  policyNumber: string;
  status: PolicyStatus;
  policyType: string;
  coverageAmount?: number;
  issuedAtUtc?: string;
  expiresAtUtc?: string;
  notes?: string;
  endorsements: PolicyEndorsement[];
}
export interface PolicyEndorsement {
  id: number;
  endorsementCode: string;
  description: string;
  premium?: number;
}

// ── Stage 17 — Delivery ───────────────────────────────────────────────────────
export type DeliveryStatus = 'Pending' | 'InTransit' | 'Delivered' | 'Confirmed' | 'Failed';
export interface DeliveryOrder {
  id: number;
  deliveryNumber: string;
  status: DeliveryStatus;
  deliveryMethod?: string;
  recipientName?: string;
  recipientAddress?: string;
  shippedAtUtc?: string;
  deliveredAtUtc?: string;
  confirmedAtUtc?: string;
  trackingNumber?: string;
}

// ── Stage 18 — Reconciliation ─────────────────────────────────────────────────
export type ReconciliationStatus = 'InProgress' | 'Complete' | 'Closed';
export interface FileReconciliation {
  id: number;
  reconciliationNumber: string;
  status: ReconciliationStatus;
  recordingConfirmed: boolean;
  allDisbursementsComplete: boolean;
  settlementBalanced: boolean;
  premiumRemitted: boolean;
  policyIssued: boolean;
  documentsDelivered: boolean;
  trustAccountBalance: number;
  trustAccountClear: boolean;
  totalRevenue?: number;
  totalDisbursements?: number;
  netSettlementAmount?: number;
  retentionYears: number;
  retentionExpiresOn?: string;
  closedAtUtc?: string;
  closureNotes?: string;
}
