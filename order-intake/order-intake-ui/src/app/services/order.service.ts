import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import {
  OrderSummary,
  OrderDetail,
  Party,
  CreateOrderRequest,
  CreatePropertyRequest,
  CreateLoanRequest,
  OrderIntakeRequest,
  UpdateOrderRequest,
  ComplianceScreening,
  TitleSearch,
  TitleExamination,
  TitleCommitment,
  UnderwritingReview,
  PricingQuote,
  DocumentPackage,
  SigningAppointment,
  SigningDocument,
  FundingRecord,
  RecordingOrder,
  DisbursementRecord,
  SettlementStatement,
  TitlePolicy,
  DeliveryOrder,
  FileReconciliation,
} from '../models/order.model';

@Injectable({ providedIn: 'root' })
export class OrderService {
  private readonly http = inject(HttpClient);
  private readonly base = '/api';

  getOrders(params?: { status?: string; search?: string; page?: number }): Observable<OrderSummary[]> {
    let httpParams = new HttpParams();
    if (params?.status) httpParams = httpParams.set('status', params.status);
    if (params?.search) httpParams = httpParams.set('search', params.search);
    if (params?.page) httpParams = httpParams.set('page', params.page);
    return this.http.get<OrderSummary[]>(`${this.base}/orders`, { params: httpParams });
  }

  getOrder(id: string): Observable<OrderDetail> {
    return this.http.get<OrderDetail>(`${this.base}/orders/${id}`);
  }

  createOrder(req: CreateOrderRequest): Observable<OrderSummary> {
    return this.http.post<OrderSummary>(`${this.base}/orders`, req);
  }

  intake(req: OrderIntakeRequest): Observable<OrderSummary> {
    return this.http.post<OrderSummary>(`${this.base}/orders/intake`, req);
  }

  // ── Elsa Workflow Integration ─────────────────────────────────────────────
  // Elsa Server runs on port 5115 (CORS open). These five calls drive the
  // NCS Order Intake workflow (Stages 1-3) one step at a time.

  // Trigger stays on /workflows/ — handled by Elsa's HttpEndpoint activity
  private readonly elsaTriggerBase = 'http://localhost:5115/workflows';
  // Step resume endpoints are minimal-API routes — must NOT be under /workflows/ (Elsa middleware owns that prefix)
  private readonly elsaStepBase = 'http://localhost:5115/api/ncs/order-intake';

  elsaTriggerOrderIntake(req: { transactionType: string; state: string; purchasePrice?: number }): Observable<{
    orderId: string; orderNumber: string; publicId: string; transactionType: string;
    status: string; message: string; resumeEventName: string;
  }> {
    return this.http.post<any>(`${this.elsaTriggerBase}/ncs/order-intake/start`, req);
  }

  elsaStep1(orderId: string, data: {
    customerName: string; contactEmail?: string; transactionType: string;
    purchasePrice?: number; propertyState: string;
  }): Observable<any> {
    return this.http.post<any>(`${this.elsaStepBase}/step1`, { orderId, ...data });
  }

  elsaStep2Parties(orderId: string, parties: Array<{
    partyName: string; role: string; partyType: string;
    email?: string; phone?: string; isPrimary?: boolean;
  }>): Observable<any> {
    return this.http.post<any>(`${this.elsaStepBase}/step2`, { orderId, parties });
  }

  elsaStep3Property(orderId: string, property: {
    addressLine1?: string; city?: string; state?: string;
    zipCode?: string; propertyType?: string; parcelNumber?: string;
  }): Observable<any> {
    return this.http.post<any>(`${this.elsaStepBase}/step3-property`, { orderId, ...property });
  }

  elsaStep3Loan(orderId: string, loan: {
    loanAmount?: number; loanType?: string; lienPosition?: string;
  }): Observable<any> {
    return this.http.post<any>(`${this.elsaStepBase}/step3-loan`, { orderId, ...loan });
  }

  updateOrder(id: string, req: UpdateOrderRequest): Observable<OrderSummary> {
    return this.http.patch<OrderSummary>(`${this.base}/orders/${id}`, req);
  }

  addParty(orderId: string, partyPublicId: string, role: string, isPrimary: boolean): Observable<void> {
    return this.http.post<void>(`${this.base}/orders/${orderId}/parties`, {
      partyPublicId,
      role,
      isPrimary,
    });
  }

  removeParty(orderId: string, partyId: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/orders/${orderId}/parties/${partyId}`);
  }

  addProperty(orderId: string, req: CreatePropertyRequest): Observable<void> {
    return this.http.post<void>(`${this.base}/orders/${orderId}/properties`, req);
  }

  addLoan(orderId: string, req: CreateLoanRequest): Observable<void> {
    return this.http.post<void>(`${this.base}/orders/${orderId}/loans`, req);
  }

  getParties(search?: string): Observable<Party[]> {
    let params = new HttpParams();
    if (search) params = params.set('search', search);
    return this.http.get<Party[]>(`${this.base}/parties`, { params });
  }

  createParty(req: Partial<Party>): Observable<Party> {
    return this.http.post<Party>(`${this.base}/parties`, req);
  }

  // Stage 4 — Compliance Screenings
  getScreenings(orderId: string): Observable<ComplianceScreening[]> {
    return this.http.get<ComplianceScreening[]>(`${this.base}/orders/${orderId}/compliance-screenings`);
  }

  startScreening(orderId: string, screeningType: string, screenedBySystem?: string): Observable<ComplianceScreening> {
    return this.http.post<ComplianceScreening>(`${this.base}/orders/${orderId}/compliance-screenings`, { screeningType, screenedBySystem });
  }

  updateScreening(orderId: string, screeningId: number, payload: {
    status: string; resultDetail?: string; reviewNotes?: string; reviewedBy?: string;
  }): Observable<ComplianceScreening> {
    return this.http.patch<ComplianceScreening>(`${this.base}/orders/${orderId}/compliance-screenings/${screeningId}`, payload);
  }

  // Stage 5 — Title Searches
  getTitleSearches(orderId: string): Observable<TitleSearch[]> {
    return this.http.get<TitleSearch[]>(`${this.base}/orders/${orderId}/title-searches`);
  }

  createTitleSearch(orderId: string, payload: {
    searchType: string; searchProvider?: string; searchReferenceNumber?: string; notes?: string;
  }): Observable<TitleSearch> {
    return this.http.post<TitleSearch>(`${this.base}/orders/${orderId}/title-searches`, payload);
  }

  updateTitleSearchStatus(orderId: string, searchId: number, status: string, notes?: string): Observable<TitleSearch> {
    return this.http.patch<TitleSearch>(`${this.base}/orders/${orderId}/title-searches/${searchId}/status`, { status, notes });
  }

  // Stage 6 — Title Examination
  getExamination(orderId: string): Observable<TitleExamination> {
    return this.http.get<TitleExamination>(`${this.base}/orders/${orderId}/examination`);
  }

  createExamination(orderId: string, payload: {
    examinerName?: string; vestingStatement?: string; examinationOpinion?: string; notes?: string;
  }): Observable<TitleExamination> {
    return this.http.post<TitleExamination>(`${this.base}/orders/${orderId}/examination`, payload);
  }

  updateExamination(orderId: string, payload: {
    status: string; vestingStatement?: string; examinationOpinion?: string; notes?: string;
  }): Observable<TitleExamination> {
    return this.http.patch<TitleExamination>(`${this.base}/orders/${orderId}/examination`, payload);
  }

  addFinding(orderId: string, payload: {
    findingType: string; priority: string; description: string;
    holderName?: string; amount?: number; recordedReference?: string; recordedDate?: string;
  }): Observable<unknown> {
    return this.http.post(`${this.base}/orders/${orderId}/examination/findings`, payload);
  }

  // Stage 7 — Title Commitment
  getCommitment(orderId: string): Observable<TitleCommitment> {
    return this.http.get<TitleCommitment>(`${this.base}/orders/${orderId}/commitment`);
  }

  createCommitment(orderId: string, payload: {
    commitmentNumber?: string; insuredAmount?: number; proposedInsured?: string;
    vestingAfterClosing?: string; legalDescription?: string; notes?: string;
  }): Observable<TitleCommitment> {
    return this.http.post<TitleCommitment>(`${this.base}/orders/${orderId}/commitment`, payload);
  }

  updateCommitment(orderId: string, payload: {
    status: string; insuredAmount?: number; proposedInsured?: string;
    vestingAfterClosing?: string; legalDescription?: string; issuedBy?: string; notes?: string;
  }): Observable<TitleCommitment> {
    return this.http.patch<TitleCommitment>(`${this.base}/orders/${orderId}/commitment`, payload);
  }

  // Stage 8 — Underwriting
  getUnderwriting(orderId: string): Observable<UnderwritingReview> {
    return this.http.get<UnderwritingReview>(`${this.base}/orders/${orderId}/underwriting`);
  }

  createUnderwritingReview(orderId: string, payload: {
    underwriterName?: string; riskSummary?: string;
    liabilityAboveThreshold?: boolean; liabilityAmount?: number;
  }): Observable<UnderwritingReview> {
    return this.http.post<UnderwritingReview>(`${this.base}/orders/${orderId}/underwriting`, payload);
  }

  updateUnderwritingReview(orderId: string, payload: {
    status: string; riskSummary?: string; approvalNotes?: string;
  }): Observable<UnderwritingReview> {
    return this.http.patch<UnderwritingReview>(`${this.base}/orders/${orderId}/underwriting`, payload);
  }

  // Stage 8 — Pricing
  getPricing(orderId: string): Observable<any[]> {
    return this.http.get<any[]>(`${this.base}/orders/${orderId}/pricing`);
  }
  createPricing(orderId: string, payload: Partial<PricingQuote>): Observable<any> {
    return this.http.post<any>(`${this.base}/orders/${orderId}/pricing`, payload);
  }
  approvePricing(orderId: string, quoteId: number): Observable<any> {
    return this.http.post<any>(`${this.base}/orders/${orderId}/pricing/${quoteId}/approve`, {});
  }

  // Stage 10 — Document Exchange
  getDocPackage(orderId: string): Observable<any> {
    return this.http.get<any>(`${this.base}/orders/${orderId}/document-exchange`);
  }
  createDocPackage(orderId: string, payload: {
    packageType?: string; recipientName?: string; recipientEmail?: string;
    deliveryMethod?: string; documentTypes: string[]; notes?: string;
  }): Observable<any> {
    return this.http.post<any>(`${this.base}/orders/${orderId}/document-exchange`, {
      packageType: payload.packageType ?? 'ClosingPackage',
      recipientName: payload.recipientName ?? 'Closing Agent',
      recipientEmail: payload.recipientEmail ?? null,
      deliveryMethod: payload.deliveryMethod ?? 'Email',
      documentTypes: payload.documentTypes,
      notes: payload.notes ?? null
    });
  }
  sendDocPackage(orderId: string, packageId: number): Observable<any> {
    return this.http.post<any>(`${this.base}/orders/${orderId}/document-exchange/${packageId}/send`, {});
  }
  acknowledgeDocPackage(orderId: string, packageId: number): Observable<any> {
    return this.http.post<any>(`${this.base}/orders/${orderId}/document-exchange/${packageId}/acknowledge`, {});
  }

  // Stage 11 — Signing
  getSigning(orderId: string): Observable<any> {
    return this.http.get<any>(`${this.base}/orders/${orderId}/signing`);
  }
  getSigningAppointment(orderId: string, appointmentId: number): Observable<any> {
    return this.http.get<any>(`${this.base}/orders/${orderId}/signing/${appointmentId}`);
  }
  scheduleSigning(orderId: string, payload: { scheduledAtUtc: string; location?: string; notaryName?: string; method?: string }): Observable<any> {
    return this.http.post<any>(`${this.base}/orders/${orderId}/signing`, {
      method: payload.method ?? 'InPerson',
      scheduledAtUtc: payload.scheduledAtUtc,
      location: payload.location ?? null,
      notes: null
    });
  }
  signDocument(orderId: string, appointmentId: number, docId: number, signedByName: string): Observable<any> {
    return this.http.post<any>(`${this.base}/orders/${orderId}/signing/${appointmentId}/documents/${docId}/sign`, { signedByName });
  }
  completeSigning(orderId: string, appointmentId: number, notaryName?: string): Observable<any> {
    return this.http.post<any>(`${this.base}/orders/${orderId}/signing/${appointmentId}/complete`, {
      notaryName: notaryName ?? null, notaryCommissionNumber: null
    });
  }

  // Stage 12 — Funding
  getFunding(orderId: string): Observable<any[]> {
    return this.http.get<any[]>(`${this.base}/orders/${orderId}/funding`);
  }
  createFunding(orderId: string, payload: { lenderName: string; loanAmount?: number; notes?: string }): Observable<any> {
    return this.http.post<any>(`${this.base}/orders/${orderId}/funding`, payload);
  }
  receiveWire(orderId: string, fundingId: number, payload: { amountReceived: number }): Observable<any> {
    return this.http.post<any>(`${this.base}/orders/${orderId}/funding/${fundingId}/receive-wire`, payload);
  }
  confirmGoodFunds(orderId: string, fundingId: number): Observable<any> {
    return this.http.post<any>(`${this.base}/orders/${orderId}/funding/${fundingId}/confirm-good-funds`, {});
  }

  // Stage 13 — Recording
  getRecording(orderId: string): Observable<any[]> {
    return this.http.get<any[]>(`${this.base}/orders/${orderId}/recording`);
  }
  submitRecording(orderId: string, payload: { countyName?: string; stateCode?: string; uccFilingRequired?: boolean; notes?: string }): Observable<any> {
    return this.http.post<any>(`${this.base}/orders/${orderId}/recording`, payload);
  }
  confirmRecording(orderId: string, recordingId: number, payload: { instrumentNumber?: string; bookAndPage?: string }): Observable<any> {
    return this.http.post<any>(`${this.base}/orders/${orderId}/recording/${recordingId}/confirm`, payload);
  }

  // Stage 14 — Disbursement
  getDisbursement(orderId: string): Observable<any[]> {
    return this.http.get<any[]>(`${this.base}/orders/${orderId}/disbursement`);
  }
  createDisbursement(orderId: string, payload: { payeeName: string; payeeType: string; amount: number; method: string; notes?: string }): Observable<any> {
    return this.http.post<any>(`${this.base}/orders/${orderId}/disbursement`, payload);
  }
  authorizeDisbursement(orderId: string, disbursementId: number): Observable<any> {
    return this.http.post<any>(`${this.base}/orders/${orderId}/disbursement/${disbursementId}/authorize`, {});
  }
  completeDisbursement(orderId: string, disbursementId: number, payload: { wimsOutgoingId?: string }): Observable<any> {
    return this.http.post<any>(`${this.base}/orders/${orderId}/disbursement/${disbursementId}/complete`, payload);
  }

  // Stage 15 — Settlement
  getSettlement(orderId: string): Observable<SettlementStatement> {
    return this.http.get<SettlementStatement>(`${this.base}/orders/${orderId}/settlement`);
  }
  createSettlement(orderId: string, payload: {
    purchasePrice: number; loanProceeds: number; earnestMoneyDeposit: number;
    sellerCredits: number; otherCredits: number; payoffToExistingLender: number;
    netProceedsToSeller: number; titleInsurancePremium: number; recordingFees: number;
    transferTaxes: number; closingCosts: number; otherDisbursements: number;
  }): Observable<SettlementStatement> {
    return this.http.post<SettlementStatement>(`${this.base}/orders/${orderId}/settlement`, payload);
  }
  reconcileSettlement(orderId: string): Observable<any> {
    return this.http.post<any>(`${this.base}/orders/${orderId}/settlement/reconcile`, {
      titleSystemReconciled: true, escrowLedgerReconciled: true, lenderCdReconciled: true
    });
  }

  // Stage 16 — Policy
  getPolicy(orderId: string): Observable<any[]> {
    return this.http.get<any[]>(`${this.base}/orders/${orderId}/policy`);
  }
  createPolicy(orderId: string, payload: {
    policyType: string; insuredAmount: number; insuredName?: string;
    legalDescription?: string; policyForm?: string;
    endorsements?: Array<{ code: string; name: string; premium: number }>;
  }): Observable<any> {
    return this.http.post<any>(`${this.base}/orders/${orderId}/policy`, {
      policyType: payload.policyType,
      insuredAmount: payload.insuredAmount,
      insuredName: payload.insuredName ?? null,
      legalDescription: payload.legalDescription ?? null,
      policyForm: payload.policyForm ?? null,
      settlementDate: null,
      biRequirementsSatisfiedDate: null,
      stewartConnectJacketId: null,
      endorsements: payload.endorsements ?? []
    });
  }
  issuePolicy(orderId: string, policyId: number): Observable<any> {
    return this.http.post<any>(`${this.base}/orders/${orderId}/policy/${policyId}/issue`, {});
  }

  // Stage 17 — Delivery
  getDelivery(orderId: string): Observable<any[]> {
    return this.http.get<any[]>(`${this.base}/orders/${orderId}/delivery`);
  }
  createDelivery(orderId: string, payload: { recipientName: string; recipientType?: string; deliveryMethod?: string; recipientEmail?: string; documents?: string[]; notes?: string }): Observable<any> {
    return this.http.post<any>(`${this.base}/orders/${orderId}/delivery`, {
      recipientName: payload.recipientName,
      recipientType: payload.recipientType ?? 'Buyer',
      recipientEmail: payload.recipientEmail ?? null,
      deliveryMethod: payload.deliveryMethod ?? 'Email',
      carrier: null,
      trackingNumber: null,
      serviceLevel: null,
      electronicPackageUrl: null,
      documents: payload.documents ?? ['TitlePolicy', 'ClosingDisclosure', 'DeedOfTrust'],
      notes: payload.notes ?? null
    });
  }
  confirmDelivery(orderId: string, deliveryId: number): Observable<any> {
    return this.http.post<any>(`${this.base}/orders/${orderId}/delivery/${deliveryId}/confirm-delivery`, {
      confirmationReference: `DEL-CONF-${Date.now()}`
    });
  }

  // Stage 18 — Reconciliation
  getReconciliation(orderId: string): Observable<FileReconciliation> {
    return this.http.get<FileReconciliation>(`${this.base}/orders/${orderId}/reconciliation`);
  }
  startReconciliation(orderId: string): Observable<FileReconciliation> {
    return this.http.post<FileReconciliation>(`${this.base}/orders/${orderId}/reconciliation/start`, {});
  }
  closeFile(orderId: string, payload: { closureNotes?: string }): Observable<FileReconciliation> {
    return this.http.post<FileReconciliation>(`${this.base}/orders/${orderId}/reconciliation/close`, payload);
  }
}
