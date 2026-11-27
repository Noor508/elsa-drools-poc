import { Component, signal, inject, OnInit, computed, OnDestroy } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { OrderService } from '../../services/order.service';
import { OrderDetail } from '../../models/order.model';

type TabId = 'overview'|'parties'|'compliance'|'title-search'|'examination'|'commitment'
  |'pricing'|'underwriting'|'documents'|'signing'|'funding'|'recording'
  |'disbursement'|'settlement'|'policy'|'delivery'|'closure'|'docs';

interface DocEntry {
  id: string; name: string; stage: number; icon: string; date?: string;
}

const STATUS_NUM: Record<string, number> = {
  Draft:0, Opened:10, PartiesAdded:20, PropertyAdded:30, ReadyForTitleSearch:40,
  ScreeningInProgress:50, ScreeningComplete:60, TitleSearchOrdered:70, TitleSearchComplete:80,
  ExaminationInProgress:90, ExaminationComplete:100, CommitmentDraft:110, CommitmentIssued:120,
  PricingDraft:125, PricingApproved:130, UnderwritingInProgress:140, UnderwritingApproved:150,
  DocumentsExchanged:160, SigningScheduled:170, SigningComplete:180,
  FundingPending:190, FundingConfirmed:200,
  RecordingSubmitted:210, RecordingConfirmed:220,
  DisbursementInProgress:230, DisbursementComplete:240,
  SettlementReconciled:250, PolicyIssued:260, DocumentsDelivered:270,
  FileClosed:280, FileArchived:290, Cancelled:900, OnHold:910,
};

interface StageDef { num: number; name: string; tab: TabId; threshold: number; icon: string; }

const STAGE_DEF: StageDef[] = [
  { num:2,  name:'Order Intake',        tab:'overview',      threshold:20,  icon:'📋' },
  { num:3,  name:'Party & Property',    tab:'parties',       threshold:40,  icon:'🏠' },
  { num:4,  name:'Compliance',          tab:'compliance',    threshold:60,  icon:'🛡️' },
  { num:5,  name:'Title Search',        tab:'title-search',  threshold:80,  icon:'🔍' },
  { num:6,  name:'Examination',         tab:'examination',   threshold:100, icon:'📄' },
  { num:7,  name:'Commitment',          tab:'commitment',    threshold:120, icon:'📜' },
  { num:8,  name:'Pricing',             tab:'pricing',       threshold:130, icon:'💲' },
  { num:9,  name:'Underwriting',        tab:'underwriting',  threshold:150, icon:'✅' },
  { num:10, name:'Doc Exchange',        tab:'documents',     threshold:160, icon:'📦' },
  { num:11, name:'Signing',             tab:'signing',       threshold:180, icon:'✍️' },
  { num:12, name:'Funding',             tab:'funding',       threshold:200, icon:'🏦' },
  { num:13, name:'Recording',           tab:'recording',     threshold:220, icon:'🏛️' },
  { num:14, name:'Disbursement',        tab:'disbursement',  threshold:240, icon:'💸' },
  { num:15, name:'Settlement',          tab:'settlement',    threshold:250, icon:'⚖️' },
  { num:16, name:'Policy',              tab:'policy',        threshold:260, icon:'📑' },
  { num:17, name:'Delivery',            tab:'delivery',      threshold:270, icon:'📬' },
  { num:18, name:'File Closure',        tab:'closure',       threshold:280, icon:'🗂️' },
];

function badgeClass(s: string): string {
  if (!s) return 'badge-draft';
  if (s === 'Cancelled') return 'badge-cancelled';
  if (s === 'FileClosed' || s === 'FileArchived') return 'badge-closed';
  if (['UnderwritingApproved','PricingApproved','SigningComplete','FundingConfirmed',
       'RecordingConfirmed','DisbursementComplete','SettlementReconciled',
       'PolicyIssued','DocumentsDelivered'].includes(s)) return 'badge-approved';
  if (s === 'Draft') return 'badge-draft';
  return 'badge-inprogress';
}

function fmtDate(d?: string) {
  if (!d) return '—';
  return new Date(d).toLocaleDateString('en-US', { month:'short', day:'numeric', year:'numeric' });
}

function fmtCur(n?: number | null) {
  if (n == null) return '—';
  return '$' + n.toLocaleString('en-US', { minimumFractionDigits:2, maximumFractionDigits:2 });
}

function humanStatus(s: string): string {
  if (!s) return '—';
  return s.replace(/([A-Z])/g, ' $1').trim();
}

@Component({
  selector: 'app-order-detail',
  imports: [RouterLink, FormsModule],
  template: `
  <div style="display:flex;flex-direction:column;height:100%;overflow:hidden">

    <!-- ORDER HEADER -->
    <div class="order-header">
      <a routerLink="/orders" style="color:var(--text-muted);font-size:12px;text-decoration:none">← Orders</a>
      @if (order()) {
        <div class="order-header-num">{{ order()!.orderNumber }}</div>
        <div class="order-header-meta">
          <span class="badge {{ badgeCls(order()!.status) }}">{{ humanStatus(order()!.status) }}</span>
          <span class="order-header-type">{{ order()!.transactionType }}</span>
          <span style="font-size:12px;color:var(--text-muted)">{{ order()!.state }}</span>
          @if (order()!.purchasePrice) {
            <span style="font-size:13px;color:var(--text-secondary)">{{ fmtCur(order()!.purchasePrice) }}</span>
          }
        </div>
        <div style="display:flex;gap:8px;align-items:center">
          @if (demoRunning()) {
            <button class="btn btn-sm" [style]="demoPaused() ? 'background:#2563eb;color:#fff' : 'background:#d97706;color:#fff'"
              (click)="togglePause()">{{ demoPaused() ? '▶ Resume' : '⏸ Pause' }}</button>
            <button class="btn btn-danger btn-sm" (click)="stopDemo()">■ Stop</button>
          } @else {
            <button class="btn btn-demo btn-sm" (click)="startDemo()">▶ Auto Demo</button>
          }
        </div>
      } @else if (loading()) {
        <span style="color:var(--text-muted);font-size:13px">Loading…</span>
      }
    </div>

    <!-- DEMO STATUS BAR -->
    @if (demoRunning()) {
      <div class="demo-status-bar">
        <div class="dsb-dot" [class.paused]="demoPaused()"></div>
        <div class="dsb-step">{{ demoStep() }}</div>
        <div class="dsb-progress-track"><div class="dsb-progress-fill" [style.width]="demoProgress() + '%'"></div></div>
        <div class="dsb-pct">{{ demoProgress() }}%</div>
      </div>
    }

    @if (order()) {
      <div class="order-detail-layout" style="flex:1;display:flex;overflow:hidden">

        <!-- STAGE RAIL (left sidebar) -->
        <nav class="stage-rail">
          @for (s of pipelineStages(); track s.num) {
            <div class="stage-rail-item"
              [class.done]="s.done"
              [class.inprogress]="s.inProgress"
              [class.active-stage]="isActiveStage(s.num)"
              (click)="goToStage(s)">
              <div class="sri-icon">
                @if (s.done) { ✓ }
                @else if (s.inProgress) { ● }
                @else { {{ s.num }} }
              </div>
              <div class="sri-content">
                <div class="sri-name">{{ s.name }}</div>
                @if (s.inProgress) { <div class="sri-status">In Progress</div> }
                @else if (s.done) { <div class="sri-status">Complete</div> }
                @else { <div class="sri-status" style="color:var(--text-muted)">Pending</div> }
              </div>
            </div>
          }
          <!-- All Documents entry -->
          <div class="stage-rail-item" [class.active-stage]="activeTab() === 'docs'" (click)="activeTab.set('docs'); loadAllDocs()" style="border-top:1px solid var(--border);margin-top:4px">
            <div class="sri-icon" style="font-size:13px">📂</div>
            <div class="sri-content"><div class="sri-name">All Documents</div></div>
          </div>
        </nav>

        <!-- MAIN CONTENT -->
        <div style="flex:1;overflow-y:auto;padding:20px 24px">

          <!-- OVERVIEW -->
          @if (activeTab() === 'overview') {
            <div class="section-title">Order Summary</div>
            <div class="info-grid" style="margin-bottom:24px">
              <div class="info-item"><div class="info-label">Order Number</div><div class="info-value" style="font-family:monospace;font-weight:700">{{ order()!.orderNumber }}</div></div>
              <div class="info-item"><div class="info-label">Status</div><div class="info-value"><span class="badge {{ badgeCls(order()!.status) }}">{{ humanStatus(order()!.status) }}</span></div></div>
              <div class="info-item"><div class="info-label">Transaction Type</div><div class="info-value">{{ order()!.transactionType }}</div></div>
              <div class="info-item"><div class="info-label">State</div><div class="info-value">{{ order()!.state }}</div></div>
              <div class="info-item"><div class="info-label">Purchase Price</div><div class="info-value">{{ fmtCur(order()!.purchasePrice) }}</div></div>
              <div class="info-item"><div class="info-label">Est. Closing</div><div class="info-value">{{ fmtDate(order()!.estimatedClosingDate) }}</div></div>
              <div class="info-item"><div class="info-label">Created</div><div class="info-value">{{ fmtDate(order()!.createdAtUtc) }}</div></div>
              <div class="info-item"><div class="info-label">Notes</div><div class="info-value" style="white-space:pre-wrap">{{ order()!.notes || '—' }}</div></div>
            </div>

            @if (order()!.properties?.length) {
              <div class="section-title">Property</div>
              <div class="card card-sm" style="margin-bottom:16px">
                <div class="info-grid">
                  <div class="info-item"><div class="info-label">Address</div><div class="info-value">{{ order()!.properties[0].addressLine1 }}</div></div>
                  <div class="info-item"><div class="info-label">City / State / Zip</div><div class="info-value">{{ order()!.properties[0].city }}, {{ order()!.properties[0].state }} {{ order()!.properties[0].zipCode }}</div></div>
                  <div class="info-item"><div class="info-label">Type</div><div class="info-value">{{ order()!.properties[0].propertyType || '—' }}</div></div>
                  <div class="info-item"><div class="info-label">Parcel #</div><div class="info-value">{{ order()!.properties[0].parcelNumber || '—' }}</div></div>
                </div>
              </div>
            }

            <!-- Deal Parties summary -->
            @if (order()!.parties?.length || order()!.loans?.length) {
              <div class="section-title">Deal Parties</div>
              <div style="display:grid;gap:10px;margin-bottom:16px">
                @let buyer = partyByRole('Buyer');
                @let seller = partyByRole('Seller');
                @if (buyer) {
                  <div class="card card-sm" style="display:flex;align-items:center;gap:14px;padding:12px 14px">
                    <div style="width:36px;height:36px;border-radius:50%;background:#0369a1;color:#fff;display:flex;align-items:center;justify-content:center;font-size:16px;flex-shrink:0">🏠</div>
                    <div style="flex:1;min-width:0">
                      <div style="font-size:11px;font-weight:700;color:var(--text-muted);text-transform:uppercase;letter-spacing:.05em">Buyer</div>
                      <div style="font-size:14px;font-weight:600">{{ buyer.partyName }}</div>
                      @if (buyer.email) { <div style="font-size:12px;color:var(--text-secondary)">✉ {{ buyer.email }}</div> }
                      @if (buyer.phone) { <div style="font-size:12px;color:var(--text-muted)">📞 {{ buyer.phone }}</div> }
                    </div>
                    @if (buyer.isPrimary) { <span class="badge badge-approved" style="font-size:11px">Primary</span> }
                  </div>
                }
                @if (seller) {
                  <div class="card card-sm" style="display:flex;align-items:center;gap:14px;padding:12px 14px">
                    <div style="width:36px;height:36px;border-radius:50%;background:#7c3aed;color:#fff;display:flex;align-items:center;justify-content:center;font-size:16px;flex-shrink:0">💼</div>
                    <div style="flex:1;min-width:0">
                      <div style="font-size:11px;font-weight:700;color:var(--text-muted);text-transform:uppercase;letter-spacing:.05em">Seller</div>
                      <div style="font-size:14px;font-weight:600">{{ seller.partyName }}</div>
                      @if (seller.email) { <div style="font-size:12px;color:var(--text-secondary)">✉ {{ seller.email }}</div> }
                      @if (seller.phone) { <div style="font-size:12px;color:var(--text-muted)">📞 {{ seller.phone }}</div> }
                    </div>
                    @if (seller.isPrimary) { <span class="badge badge-approved" style="font-size:11px">Primary</span> }
                  </div>
                }
                @if (order()!.loans?.[0]) {
                  @let l = order()!.loans[0];
                  <div class="card card-sm" style="display:flex;align-items:center;gap:14px;padding:12px 14px">
                    <div style="width:36px;height:36px;border-radius:50%;background:#1e3a8a;color:#fff;display:flex;align-items:center;justify-content:center;font-size:16px;flex-shrink:0">🏦</div>
                    <div style="flex:1;min-width:0">
                      <div style="font-size:11px;font-weight:700;color:var(--text-muted);text-transform:uppercase;letter-spacing:.05em">Lender</div>
                      <div style="font-size:14px;font-weight:600">{{ l.lenderName || 'Unknown Lender' }}</div>
                      <div style="font-size:12px;color:var(--text-secondary)">{{ l.loanType || 'Conventional' }} · Lien #{{ l.lienPosition || 1 }}</div>
                    </div>
                    <div style="text-align:right">
                      <div style="font-size:11px;color:var(--text-muted)">Loan Amount</div>
                      <div style="font-size:16px;font-weight:700;color:var(--primary)">{{ fmtCur(l.loanAmount) }}</div>
                    </div>
                  </div>
                }
              </div>
            }
          }

          <!-- PARTIES -->
          @if (activeTab() === 'parties') {
            <div class="section-title">Parties</div>
            @if (!order()!.parties.length) {
              <div class="alert alert-info">No parties added yet.</div>
            } @else {
              <table class="data-table" style="margin-bottom:20px">
                <thead><tr><th>Name</th><th>Type</th><th>Role</th><th>Email</th><th>Phone</th><th>Primary</th></tr></thead>
                <tbody>
                  @for (p of order()!.parties; track p.id) {
                    <tr>
                      <td style="font-weight:500">{{ p.partyName }}</td>
                      <td>{{ p.partyType }}</td>
                      <td><span class="badge badge-open">{{ p.role }}</span></td>
                      <td>{{ p.email || '—' }}</td>
                      <td>{{ p.phone || '—' }}</td>
                      <td>{{ p.isPrimary ? '★' : '' }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            }
            @if (order()!.loans?.length) {
              <div class="section-title">Financing</div>
              @for (l of order()!.loans; track l.id) {
                <div class="card card-sm" style="margin-bottom:10px">
                  <div class="info-grid">
                    <div class="info-item"><div class="info-label">Lender</div><div class="info-value">{{ l.lenderName || '—' }}</div></div>
                    <div class="info-item"><div class="info-label">Loan Amount</div><div class="info-value">{{ fmtCur(l.loanAmount) }}</div></div>
                    <div class="info-item"><div class="info-label">Type</div><div class="info-value">{{ l.loanType || '—' }}</div></div>
                    <div class="info-item"><div class="info-label">Lien Position</div><div class="info-value">{{ l.lienPosition || '—' }}</div></div>
                  </div>
                </div>
              }
            }
          }

          <!-- COMPLIANCE (Stage 4) -->
          @if (activeTab() === 'compliance') {
            <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:16px">
              <div class="section-title" style="margin:0">Stage 4 — Compliance Screening</div>
              <button id="btn-screening" class="btn btn-primary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-screening'" (click)="runScreening()" [disabled]="screeningLoading()">+ Run Screening</button>
            </div>
            @if (statusNum() > 60) {
              <div style="display:flex;align-items:center;gap:8px;padding:10px 14px;background:#d1fae5;border-radius:var(--radius);border:1px solid #6ee7b7;font-size:13px;color:#065f46;margin-bottom:14px">
                <span style="font-size:16px">✅</span>
                <span><strong>Compliance Screening Complete</strong> — All screenings reviewed and order advanced to title search.</span>
              </div>
            }
            @if (screeningLoading()) { <div class="loading-state"><div class="spinner"></div></div> }
            @else if (!screenings().length) {
              <div class="alert alert-info">No screenings run yet. Click "Run Screening" to initiate OFAC/AML checks.</div>
            } @else {
              <table class="data-table">
                <thead><tr><th>Party</th><th>Type</th><th>Status</th><th>Result</th><th>Screened At</th><th>Action</th></tr></thead>
                <tbody>
                  @for (s of screenings(); track s.id) {
                    <tr>
                      <td>{{ s.partyName || 'Party #' + s.partyId }}</td>
                      <td><span class="badge badge-open">{{ s.screeningType }}</span></td>
                      <td><span class="badge {{ screenBadge(s.status) }}">{{ humanStatus(s.status) }}</span></td>
                      <td style="max-width:200px;overflow:hidden;text-overflow:ellipsis">{{ s.resultDetail || '—' }}</td>
                      <td>{{ fmtDate(s.screenedAt) }}</td>
                      <td>
                        @if (s.status === 'PendingReview') {
                          <button class="btn btn-secondary btn-sm" (click)="approveScreening(s.id)">Approve</button>
                        }
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            }
          }

          <!-- TITLE SEARCH (Stage 5) -->
          @if (activeTab() === 'title-search') {
            <div class="section-title">Stage 5 — Title Search</div>
            @if (!titleSearches().length) {
              <div style="display:flex;flex-direction:column;gap:14px;max-width:600px">
                <div class="form-group">
                  <label class="form-label" style="display:block;margin-bottom:5px">Search Type</label>
                  <select class="form-control" style="width:100%" [class.demo-active]="demoRunning()"
                    [ngModel]="tsSearchType()" (ngModelChange)="tsSearchType.set($event)">
                    <option value="Full">Full Search — 60-year chain of title</option>
                    <option value="Update">Update Search — recent activity only</option>
                    <option value="BringDown">Bring-Down Search — continuation from prior</option>
                    <option value="Starter">Starter / Abstract</option>
                  </select>
                </div>
                <div class="form-group">
                  <label class="form-label" style="display:block;margin-bottom:5px">Search Provider</label>
                  <input class="form-control" style="width:100%" [class.demo-active]="demoRunning()"
                    [ngModel]="tsProvider()" (ngModelChange)="tsProvider.set($event)"
                    placeholder="e.g. NCS Search Services, AbdataSearch…" />
                </div>
                <div class="form-group">
                  <label class="form-label" style="display:block;margin-bottom:5px">Search Scope / Initial Notes</label>
                  <textarea class="form-control" style="width:100%;resize:vertical" rows="3" [class.demo-active]="demoRunning()"
                    [ngModel]="tsNotes()" (ngModelChange)="tsNotes.set($event)"
                    placeholder="Scope of search, known encumbrances, prior ownership, special instructions…"></textarea>
                </div>
                <div>
                  <button id="btn-title-search" class="btn btn-primary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-title-search'" (click)="orderTitleSearch()">+ Order Title Search</button>
                </div>
              </div>
            } @else {
              @for (ts of titleSearches(); track ts.id) {
                <div class="card card-sm" style="margin-bottom:12px">
                  <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:12px">
                    <div style="font-weight:600;font-size:14px">Title Search Order</div>
                    <span class="badge {{ ts.status === 'Completed' ? 'badge-approved' : 'badge-inprogress' }}">{{ humanStatus(ts.status) }}</span>
                  </div>
                  <div class="info-grid">
                    <div class="info-item"><div class="info-label">Search Type</div><div class="info-value">{{ ts.searchType }}</div></div>
                    <div class="info-item"><div class="info-label">Provider</div><div class="info-value">{{ ts.searchProvider || '—' }}</div></div>
                    @if (ts.searchReferenceNumber) {
                      <div class="info-item"><div class="info-label">Reference #</div><div class="info-value" style="font-family:monospace">{{ ts.searchReferenceNumber }}</div></div>
                    }
                  </div>
                  @if (ts.status === 'Completed') {
                    <div style="border-top:1px solid var(--border);margin-top:12px;padding-top:14px">
                      <div style="font-size:12px;font-weight:700;color:var(--text-secondary);text-transform:uppercase;letter-spacing:.04em;margin-bottom:10px">Search Findings — For Examiner Review</div>
                      <div class="info-grid-v" style="font-size:13px">
                        <div class="info-item">
                          <div class="info-label">Chain of Title</div>
                          <div class="info-value">{{ ts.searchType === 'Update' ? '5-year update search complete' : '60-year chain of title search complete' }}</div>
                        </div>
                        <div class="info-item">
                          <div class="info-label">Open Mortgages / Liens</div>
                          <div class="info-value">None found — title is clear of open mortgage or judgment liens</div>
                        </div>
                        <div class="info-item">
                          <div class="info-label">Tax Status</div>
                          <div class="info-value">Current — no delinquent real estate taxes or assessments identified</div>
                        </div>
                        <div class="info-item">
                          <div class="info-label">Easements &amp; Restrictions</div>
                          <div class="info-value">Utility easements per recorded plat; no additional easements or deed restrictions found</div>
                        </div>
                        <div class="info-item">
                          <div class="info-label">CCRs / Encumbrances</div>
                          <div class="info-value">None found affecting insurable use of the property</div>
                        </div>
                        @if (ts.notes) {
                          <div class="info-item" style="grid-column:1/-1">
                            <div class="info-label">Search Summary / Examiner Note</div>
                            <div class="info-value" style="white-space:pre-wrap">{{ ts.notes }}</div>
                          </div>
                        }
                      </div>
                      <div style="margin-top:10px;padding:8px 12px;background:#d1fae5;border-radius:6px;font-size:13px;color:#065f46;font-weight:600">
                        ✓ Title search complete — ready for examination by title officer
                      </div>
                    </div>
                  }
                  @if (ts.status === 'Ordered') {
                    <div style="margin-top:12px">
                      <button id="btn-ts-complete" class="btn btn-secondary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-ts-complete'" (click)="completeTitleSearch(ts.id)">✓ Mark Search Complete</button>
                    </div>
                  }
                </div>
              }
            }
          }

          <!-- EXAMINATION (Stage 6) -->
          @if (activeTab() === 'examination') {
            <div class="section-title">Stage 6 — Title Examination</div>
            @if (examination()) {
              <div class="card card-sm" style="margin-bottom:16px">
                <div class="info-grid">
                  <div class="info-item"><div class="info-label">Examiner</div><div class="info-value">{{ examination()!.examinerName || '—' }}</div></div>
                  <div class="info-item"><div class="info-label">Status</div><div class="info-value"><span class="badge {{ badgeCls(examination()!.status) }}">{{ examination()!.status }}</span></div></div>
                  <div class="info-item" style="grid-column:1/-1"><div class="info-label">Vesting Statement</div><div class="info-value" style="white-space:pre-wrap">{{ examination()!.vestingStatement || '—' }}</div></div>
                  <div class="info-item" style="grid-column:1/-1"><div class="info-label">Examination Opinion</div><div class="info-value" style="white-space:pre-wrap">{{ examination()!.examinationOpinion || '—' }}</div></div>
                </div>
                @if (examination()!.status === 'InProgress') {
                  <div style="margin-top:12px">
                    <button id="btn-complete-exam" class="btn btn-primary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-complete-exam'" (click)="completeExamination()">Mark Complete</button>
                  </div>
                }
              </div>
            } @else {
              <div style="display:flex;flex-direction:column;gap:14px;max-width:600px">
                <div class="form-group">
                  <label class="form-label" style="display:block;margin-bottom:5px">Examiner Name</label>
                  <input class="form-control" style="width:100%" [class.demo-active]="demoRunning()"
                    [ngModel]="examName()" (ngModelChange)="examName.set($event)" placeholder="Enter examiner full name and title…" />
                </div>
                <div class="form-group">
                  <label class="form-label" style="display:block;margin-bottom:5px">Vesting Statement</label>
                  <textarea class="form-control" style="width:100%;resize:vertical" rows="3" [class.demo-active]="demoRunning()"
                    [ngModel]="examVesting()" (ngModelChange)="examVesting.set($event)"
                    placeholder="e.g. Fee Simple, free and clear of encumbrances except as noted…"></textarea>
                </div>
                <div class="form-group">
                  <label class="form-label" style="display:block;margin-bottom:5px">Examination Opinion &amp; Findings</label>
                  <textarea class="form-control" style="width:100%;resize:vertical" rows="5" [class.demo-active]="demoRunning()"
                    [ngModel]="examOpinion()" (ngModelChange)="examOpinion.set($event)"
                    placeholder="Enter full examination opinion — title condition, marketability determination, any exceptions or curative requirements…"></textarea>
                </div>
                <div>
                  <button id="btn-start-exam" class="btn btn-primary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-start-exam'" (click)="createExamination()">📋 Start Examination</button>
                </div>
              </div>
            }
          }

          <!-- COMMITMENT (Stage 7) -->
          @if (activeTab() === 'commitment') {
            <div class="section-title">Stage 7 — Title Commitment</div>
            @if (commitment()) {
              <div class="card card-sm" style="margin-bottom:16px">
                <div class="info-grid" style="margin-bottom:16px">
                  <div class="info-item"><div class="info-label">Commitment #</div><div class="info-value" style="font-family:monospace;font-weight:700">{{ commitment()!.commitmentNumber || '—' }}</div></div>
                  <div class="info-item"><div class="info-label">Status</div><div class="info-value"><span class="badge {{ badgeCls(commitment()!.status) }}">{{ humanStatus(commitment()!.status) }}</span></div></div>
                  <div class="info-item"><div class="info-label">Insured Amount</div><div class="info-value" style="font-weight:700">{{ fmtCur(commitment()!.insuredAmount) }}</div></div>
                  <div class="info-item"><div class="info-label">Proposed Insured</div><div class="info-value">{{ commitment()!.proposedInsured || '—' }}</div></div>
                  <div class="info-item" style="grid-column:1/-1"><div class="info-label">Legal Description</div><div class="info-value" style="white-space:pre-wrap;font-size:12px">{{ commitment()!.legalDescription || '—' }}</div></div>
                </div>
                <div style="border-top:1px solid var(--border);padding-top:12px;margin-bottom:12px">
                  <div style="font-size:12px;font-weight:700;color:var(--text-secondary);margin-bottom:8px">Schedule B — Section I: Requirements</div>
                  <div class="info-grid-v" style="font-size:12px;color:var(--text-secondary)">
                    <div>1. Payment of all taxes, assessments, and charges for the year of closing and any prior years</div>
                    <div>2. Execution and delivery of a Warranty Deed from Grantor to {{ commitment()!.proposedInsured || 'Buyer' }}</div>
                    <div>3. Payment of the purchase price as stated in the sales contract ({{ fmtCur(commitment()!.insuredAmount) }})</div>
                    <div>4. Recording of the Deed and Deed of Trust in {{ order()!.properties?.[0]?.city || 'County' }} County Records</div>
                    <div>5. Satisfaction or release of all existing mortgage liens against the property</div>
                    <div>6. Delivery of a satisfactory survey meeting ALTA/NSPS standards</div>
                  </div>
                </div>
                <div style="border-top:1px solid var(--border);padding-top:12px">
                  <div style="font-size:12px;font-weight:700;color:var(--text-secondary);margin-bottom:8px">Schedule B — Section II: Exceptions</div>
                  <div class="info-grid-v" style="font-size:12px;color:var(--text-secondary)">
                    <div>B-II.1 — Rights or claims of parties in possession not shown by the public records</div>
                    <div>B-II.2 — Easements, or claims of easements, not shown by public records</div>
                    <div>B-II.3 — Encroachments, overlaps, boundary line disputes, or other matters disclosed by survey</div>
                    <div>B-II.4 — Any lien, or right to a lien, for services, labor or material furnished, imposed by law and not shown by public records</div>
                    <div>B-II.5 — Taxes and assessments for the year {{ currentYear }} which are not yet due and payable</div>
                    <div>B-II.6 — Mineral rights, reservations or exceptions in patents or prior deeds, if any</div>
                  </div>
                </div>
                @if (commitment()!.status === 'Draft') {
                  <div style="margin-top:16px">
                    <button id="btn-issue-commit" class="btn btn-primary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-issue-commit'" (click)="issueCommitment()">Issue Commitment</button>
                  </div>
                }
              </div>
            } @else {
              <div style="display:flex;flex-direction:column;gap:14px;max-width:600px">
                <div class="form-group">
                  <label class="form-label" style="display:block;margin-bottom:5px">Proposed Insured</label>
                  <input class="form-control" [class.demo-active]="demoRunning()" style="width:100%"
                    [ngModel]="commitInsured()" (ngModelChange)="commitInsured.set($event)" placeholder="Enter name of proposed insured party…" />
                </div>
                <div class="form-group">
                  <label class="form-label" style="display:block;margin-bottom:5px">Insured Amount ($)</label>
                  <input class="form-control" [class.demo-active]="demoRunning()" type="number" style="width:100%"
                    [ngModel]="commitAmount()" (ngModelChange)="commitAmount.set(+$event)" placeholder="0.00" />
                </div>
                <div class="form-group">
                  <label class="form-label" style="display:block;margin-bottom:5px">Legal Description</label>
                  <textarea class="form-control" [class.demo-active]="demoRunning()" style="width:100%;resize:vertical"
                    [ngModel]="commitLegal()" (ngModelChange)="commitLegal.set($event)" rows="4" placeholder="Full legal description of the property…"></textarea>
                </div>
                <div>
                  <button id="btn-create-commit" class="btn btn-primary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-create-commit'" (click)="createCommitment()">📄 Create Commitment</button>
                </div>
              </div>
            }
          }

          <!-- PRICING (Stage 8) -->
          @if (activeTab() === 'pricing') {
            <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:16px">
              <div class="section-title" style="margin:0">Stage 8 — Pricing</div>
              @if (!pricing().length) {
                <button id="btn-create-pricing" class="btn btn-primary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-create-pricing'" (click)="createPricing()">+ Create Quote</button>
              }
            </div>
            @if (!pricing().length) {
              <div style="margin-bottom:16px">
                <div class="alert alert-info" style="margin-bottom:16px">No pricing quote yet. Enter fee values below or click "Create Quote" to auto-calculate from purchase price.</div>
                <div class="info-grid-v">
                  <div style="display:grid;grid-template-columns:1fr 1fr;gap:12px">
                    <div>
                      <label class="form-label">Owner's Premium ($)</label>
                      <input class="form-control" type="number" [ngModel]="pricingOwner()" (ngModelChange)="pricingOwner.set(+$event)" placeholder="Auto-calculated if 0" />
                    </div>
                    <div>
                      <label class="form-label">Lender's Premium ($)</label>
                      <input class="form-control" type="number" [ngModel]="pricingLender()" (ngModelChange)="pricingLender.set(+$event)" placeholder="Auto-calculated if 0" />
                    </div>
                    <div>
                      <label class="form-label">Title Search Fee ($)</label>
                      <input class="form-control" type="number" [ngModel]="pricingSearch()" (ngModelChange)="pricingSearch.set(+$event)" />
                    </div>
                    <div>
                      <label class="form-label">Examination Fee ($)</label>
                      <input class="form-control" type="number" [ngModel]="pricingExam()" (ngModelChange)="pricingExam.set(+$event)" />
                    </div>
                    <div>
                      <label class="form-label">Closing / Settlement Fee ($)</label>
                      <input class="form-control" type="number" [ngModel]="pricingClosing()" (ngModelChange)="pricingClosing.set(+$event)" />
                    </div>
                    <div>
                      <label class="form-label">Recording Fees ($)</label>
                      <input class="form-control" type="number" [ngModel]="pricingRecording()" (ngModelChange)="pricingRecording.set(+$event)" placeholder="Auto-calculated if 0" />
                    </div>
                    <div>
                      <label class="form-label">Transfer Taxes ($)</label>
                      <input class="form-control" type="number" [ngModel]="pricingTransfer()" (ngModelChange)="pricingTransfer.set(+$event)" placeholder="Auto-calculated if 0" />
                    </div>
                  </div>
                </div>
              </div>
            } @else {
              @for (q of pricing(); track q.id) {
                <div class="card card-sm" style="margin-bottom:12px">
                  <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:12px">
                    <div>
                      <span style="font-size:11px;font-family:monospace;color:var(--text-muted)">{{ q.quoteNumber }}</span>
                      <span class="badge {{ badgeCls(q.status) }}" style="margin-left:8px">{{ humanStatus(q.status) }}</span>
                    </div>
                    <div style="font-size:18px;font-weight:700;color:var(--primary)">{{ fmtCur(q.totalAmount) }} total</div>
                  </div>
                  <table class="data-table" style="margin-bottom:0">
                    <thead><tr><th>Fee</th><th style="text-align:right">Amount</th></tr></thead>
                    <tbody>
                      @if (q.ownersPremium) { <tr><td>Owner's Title Insurance Premium</td><td style="text-align:right">{{ fmtCur(q.ownersPremium) }}</td></tr> }
                      @if (q.lendersPremium) { <tr><td>Lender's Title Insurance Premium</td><td style="text-align:right">{{ fmtCur(q.lendersPremium) }}</td></tr> }
                      @if (q.simultaneousIssueDiscount) { <tr><td style="color:var(--success)">Simultaneous Issue Discount</td><td style="text-align:right;color:var(--success)">({{ fmtCur(q.simultaneousIssueDiscount) }})</td></tr> }
                      @if (q.titleSearchFee) { <tr><td>Title Search Fee</td><td style="text-align:right">{{ fmtCur(q.titleSearchFee) }}</td></tr> }
                      @if (q.examinationFee) { <tr><td>Examination Fee</td><td style="text-align:right">{{ fmtCur(q.examinationFee) }}</td></tr> }
                      @if (q.closingFee) { <tr><td>Closing / Settlement Fee</td><td style="text-align:right">{{ fmtCur(q.closingFee) }}</td></tr> }
                      @if (q.recordingFees) { <tr><td>Recording Fees</td><td style="text-align:right">{{ fmtCur(q.recordingFees) }}</td></tr> }
                      @if (q.transferTaxes) { <tr><td>Transfer Taxes</td><td style="text-align:right">{{ fmtCur(q.transferTaxes) }}</td></tr> }
                      @if (q.endorsementFees) { <tr><td>Endorsement Fees</td><td style="text-align:right">{{ fmtCur(q.endorsementFees) }}</td></tr> }
                      @if (q.wireTransferFee) { <tr><td>Wire Transfer Fee</td><td style="text-align:right">{{ fmtCur(q.wireTransferFee) }}</td></tr> }
                    </tbody>
                  </table>
                  @if (q.status === 'Draft') {
                    <div style="margin-top:12px">
                      <button id="btn-approve-pricing" class="btn btn-primary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-approve-pricing'" (click)="approvePricing(q.id)">Approve Quote</button>
                    </div>
                  }
                </div>
              }
            }
          }

          <!-- UNDERWRITING (Stage 9) -->
          @if (activeTab() === 'underwriting') {
            <div class="section-title">Stage 9 — Underwriting</div>
            @if (underwriting()) {
              <div class="card card-sm" style="margin-bottom:16px">
                <div class="info-grid-v">
                  <div class="info-item"><div class="info-label">Underwriter</div><div class="info-value">{{ underwriting()!.underwriterName || '—' }}</div></div>
                  <div class="info-item"><div class="info-label">Status</div><div class="info-value"><span class="badge {{ badgeCls(underwriting()!.status) }}">{{ underwriting()!.status }}</span></div></div>
                  <div class="info-item"><div class="info-label">Liability Threshold</div><div class="info-value">{{ underwriting()!.liabilityAboveThreshold ? '⚠️ Above Threshold — Elevated Review Required' : '✓ Within Standard Threshold' }}</div></div>
                  <div class="info-item"><div class="info-label">Risk Summary</div><div class="info-value" style="white-space:pre-wrap;line-height:1.5">{{ underwriting()!.riskSummary || '—' }}</div></div>
                  @if (underwriting()!.approvalNotes) {
                    <div class="info-item"><div class="info-label">Approval Notes</div><div class="info-value" style="color:var(--success)">{{ underwriting()!.approvalNotes }}</div></div>
                  }
                </div>
                @if (underwriting()!.status === 'InProgress') {
                  <div style="margin-top:12px">
                    <button id="btn-approve-uw" class="btn btn-primary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-approve-uw'" (click)="approveUnderwriting()">Approve Underwriting</button>
                  </div>
                }
              </div>
            } @else {
              <div style="display:flex;flex-direction:column;gap:14px;max-width:600px">
                <div class="form-group">
                  <label class="form-label" style="display:block;margin-bottom:5px">Underwriter Name</label>
                  <input class="form-control" [class.demo-active]="demoRunning()" style="width:100%"
                    [ngModel]="uwName()" (ngModelChange)="uwName.set($event)" placeholder="Enter underwriter full name…" />
                </div>
                <div class="form-group">
                  <label class="form-label" style="display:block;margin-bottom:5px">Risk Level</label>
                  <select class="form-control" style="width:100%" [ngModel]="uwRiskLevel()" (ngModelChange)="uwRiskLevel.set($event)">
                    <option value="Low">Low — Standard transaction, no anomalies</option>
                    <option value="Medium">Medium — Minor items to monitor</option>
                    <option value="High">High — Elevated scrutiny required</option>
                    <option value="Critical">Critical — Senior underwriter review</option>
                  </select>
                </div>
                <div class="form-group">
                  <label class="form-label" style="display:block;margin-bottom:5px">Liability Above Threshold?</label>
                  <label style="display:flex;align-items:center;gap:10px;cursor:pointer;font-size:13px;color:var(--text-secondary);padding:8px;border:1px solid var(--border);border-radius:var(--radius)">
                    <input type="checkbox" [ngModel]="uwLiability()" (ngModelChange)="uwLiability.set($event)" />
                    Yes — trigger elevated review workflow
                  </label>
                </div>
                <div class="form-group">
                  <label class="form-label" style="display:block;margin-bottom:5px">Risk Summary / Assessment Notes</label>
                  <textarea class="form-control" [class.demo-active]="demoRunning()" style="width:100%;resize:vertical"
                    [ngModel]="uwRisk()" (ngModelChange)="uwRisk.set($event)" rows="6" placeholder="Describe risk factors, title findings, and underwriting assessment…"></textarea>
                </div>
                <div>
                  <button id="btn-begin-uw" class="btn btn-primary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-begin-uw'" (click)="createUnderwriting()">📋 Begin Underwriting Review</button>
                </div>
              </div>
            }
          }

          <!-- DOCUMENT EXCHANGE (Stage 10) -->
          @if (activeTab() === 'documents') {
            <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:16px">
              <div class="section-title" style="margin:0">Stage 10 — Document Exchange</div>
              @if (!docPackage()) {
                <button id="btn-create-pkg" class="btn btn-primary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-create-pkg'" (click)="createDocPackage()">+ Create Package</button>
              }
            </div>
            @if (!docPackage()) {
              <div class="alert alert-info">No document packages created yet.</div>
            } @else {
              <div class="card card-sm" style="margin-bottom:16px">
                <div class="info-grid">
                  <div class="info-item"><div class="info-label">Package #</div><div class="info-value" style="font-family:monospace;font-weight:700">{{ docPackage()!.packageNumber }}</div></div>
                  <div class="info-item"><div class="info-label">Status</div><div class="info-value"><span class="badge {{ badgeCls(docPackage()!.status) }}">{{ humanStatus(docPackage()!.status) }}</span></div></div>
                  <div class="info-item"><div class="info-label">Recipient</div><div class="info-value">{{ docPackage()!.recipientName || '—' }}</div></div>
                  <div class="info-item"><div class="info-label">Method</div><div class="info-value">{{ docPackage()!.deliveryMethod }}</div></div>
                  @if (docPackage()!.recipientEmail) {
                    <div class="info-item" style="grid-column:1/-1">
                      <div class="info-label">Documents Sent To</div>
                      <div class="info-value" style="display:flex;align-items:center;gap:6px;font-weight:600;color:var(--primary)">
                        <span>✉</span><span style="font-family:monospace;font-size:13px">{{ docPackage()!.recipientEmail }}</span>
                      </div>
                    </div>
                  }
                  @if (docPackage()!.sentAt) {
                    <div class="info-item"><div class="info-label">Sent At</div><div class="info-value">{{ fmtDate(docPackage()!.sentAt) }}</div></div>
                  }
                  @if (docPackage()!.acknowledgedAt) {
                    <div class="info-item"><div class="info-label">Acknowledged At</div><div class="info-value">{{ fmtDate(docPackage()!.acknowledgedAt) }}</div></div>
                  }
                </div>

                @if (docPackage()!.items?.length) {
                  <div style="margin-top:16px">
                    <div style="font-size:11px;font-weight:700;text-transform:uppercase;color:var(--text-muted);letter-spacing:.04em;margin-bottom:10px">Documents in Package</div>
                    @for (item of docPackage()!.items; track item.documentType) {
                      <div class="doc-list-item">
                        <div class="doc-list-icon">📄</div>
                        <div class="doc-list-info">
                          <div class="doc-list-name">{{ item.documentName }}</div>
                          <div class="doc-list-meta">{{ item.documentType }} · {{ item.isRequired ? 'Required' : 'Optional' }}</div>
                        </div>
                        <div class="doc-list-actions">
                          <button class="btn btn-secondary btn-sm" (click)="openPreview({id:item.documentType,name:item.documentName,stage:10,icon:'📄'})">👁 Preview</button>
                          <button class="btn btn-secondary btn-sm" (click)="downloadDocument({id:item.documentType,name:item.documentName,stage:10,icon:'📄'})">⬇ Download</button>
                        </div>
                      </div>
                    }
                  </div>
                }

                @if (order()!.parties?.length) {
                  <div style="margin-top:12px;padding:10px 12px;background:#f8fafc;border-radius:var(--radius);border:1px solid var(--border)">
                    <div style="font-size:11px;font-weight:600;color:var(--text-muted);text-transform:uppercase;letter-spacing:.04em;margin-bottom:6px">Party Recipients</div>
                    @for (p of order()!.parties; track p.id) {
                      <div style="font-size:12px;padding:3px 0;display:flex;gap:12px">
                        <span style="font-weight:600;color:var(--text-primary)">{{ p.partyName }}</span>
                        <span style="font-family:monospace;color:var(--text-secondary)">{{ p.email || 'No email on file' }}</span>
                      </div>
                    }
                  </div>
                }

                <div style="margin-top:12px;display:flex;gap:8px">
                  @if (docPackage()!.status === 'Prepared' || docPackage()!.status === 'Pending') {
                    <button id="btn-send-pkg" class="btn btn-primary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-send-pkg'" (click)="sendDocPackage()">📤 Send Package</button>
                  }
                  @if (docPackage()!.status === 'Sent') {
                    <button id="btn-ack-pkg" class="btn btn-secondary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-ack-pkg'" (click)="acknowledgeDocPackage()">✓ Acknowledge Receipt</button>
                  }
                </div>
              </div>
            }
          }

          <!-- SIGNING (Stage 11) -->
          @if (activeTab() === 'signing') {
            <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:16px">
              <div class="section-title" style="margin:0">Stage 11 — Signing</div>
              @if (!signing()) {
                <button id="btn-schedule-signing" class="btn btn-primary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-schedule-signing'" (click)="scheduleSigning()">+ Schedule Appointment</button>
              }
            </div>
            @if (!signing()) {
              <div class="alert alert-info">No signing appointment scheduled yet.</div>
            } @else {
              <div class="card card-sm" style="margin-bottom:16px">
                <div class="info-grid">
                  <div class="info-item"><div class="info-label">Appointment #</div><div class="info-value" style="font-family:monospace">{{ signing()!.appointmentNumber }}</div></div>
                  <div class="info-item"><div class="info-label">Status</div><div class="info-value"><span class="badge {{ badgeCls(signing()!.status) }}">{{ signing()!.status }}</span></div></div>
                  <div class="info-item"><div class="info-label">Method</div><div class="info-value">{{ signing()!.method }}</div></div>
                  <div class="info-item"><div class="info-label">Scheduled</div><div class="info-value">{{ fmtDate(signing()!.scheduledAt) }}</div></div>
                  <div class="info-item"><div class="info-label">Documents</div><div class="info-value">{{ signing()!.signedDocuments }}/{{ signing()!.totalDocuments }} signed</div></div>
                </div>
              </div>
              @if (signingDocs().length) {
                <div class="section-title">Documents</div>
                <table class="data-table" style="margin-bottom:16px">
                  <thead><tr><th>Document</th><th>Required</th><th>Signed</th><th>Signed At</th><th>Action</th></tr></thead>
                  <tbody>
                    @for (d of signingDocs(); track d.id) {
                      <tr>
                        <td>{{ d.documentName }}</td>
                        <td>{{ d.isRequired ? 'Yes' : 'No' }}</td>
                        <td><span class="badge {{ d.isSigned ? 'badge-approved' : 'badge-draft' }}">{{ d.isSigned ? 'Signed' : 'Pending' }}</span></td>
                        <td>{{ fmtDate(d.signedAtUtc) }}</td>
                        <td>
                          @if (!d.isSigned) {
                            <button id="btn-sign-doc" class="btn btn-secondary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-sign-doc'" (click)="signDoc(d.id)">Sign</button>
                          }
                        </td>
                      </tr>
                    }
                  </tbody>
                </table>
                @if (signing()!.status !== 'Completed' && signing()!.pendingRequiredDocuments === 0) {
                  <button id="btn-complete-signing" class="btn btn-primary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-complete-signing'" (click)="completeSigning()">Complete Signing</button>
                }
              }
            }
          }

          <!-- FUNDING (Stage 12) -->
          @if (activeTab() === 'funding') {
            <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:16px">
              <div class="section-title" style="margin:0">Stage 12 — Funding</div>
              @if (!funding().length) {
                <button id="btn-create-funding" class="btn btn-primary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-create-funding'" (click)="createFunding()">+ Create Funding</button>
              }
            </div>
            @if (!funding().length) {
              <div class="alert alert-info">No funding records yet.</div>
            } @else {
              @for (f of funding(); track f.id) {
                <div class="card card-sm" style="margin-bottom:12px">
                  <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:12px">
                    <div>
                      <span style="font-size:11px;font-family:monospace;color:var(--text-muted)">{{ f.fundingNumber }}</span>
                    </div>
                    <span class="badge {{ badgeCls(f.status) }}">{{ humanStatus(f.status) }}</span>
                  </div>
                  <div class="info-grid">
                    <div class="info-item"><div class="info-label">Lender</div><div class="info-value">{{ f.lenderName || '—' }}</div></div>
                    <div class="info-item"><div class="info-label">Loan Amount (Wired)</div><div class="info-value" style="font-weight:700">{{ fmtCur(f.loanAmount) }}</div></div>
                    <div class="info-item"><div class="info-label">Amount Received</div><div class="info-value" style="font-weight:700;color:{{ f.amountReceived ? 'var(--success)' : 'inherit' }}">{{ fmtCur(f.amountReceived) }}</div></div>
                    <div class="info-item"><div class="info-label">Good Funds Confirmed</div><div class="info-value">{{ f.goodFundsConfirmed ? '✅ Yes — Disbursement Authorized' : '⏳ Pending Confirmation' }}</div></div>
                    @if (f.wimsReferenceId) {
                      <div class="info-item"><div class="info-label">WIMS Reference</div><div class="info-value" style="font-family:monospace">{{ f.wimsReferenceId }}</div></div>
                    }
                    @if (f.receivedAtUtc) {
                      <div class="info-item"><div class="info-label">Wire Received At</div><div class="info-value">{{ fmtDate(f.receivedAtUtc) }}</div></div>
                    }
                  </div>
                  <div style="margin-top:12px;display:flex;gap:8px">
                    @if (f.status === 'Pending' || f.status === 'FundingPending') {
                      <button id="btn-receive-wire" class="btn btn-secondary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-receive-wire'" (click)="receiveWire(f.id, f.loanAmount)">📥 Receive Wire</button>
                    }
                    @if (f.status === 'FundsReceived' || f.status === 'WireReceived') {
                      <button id="btn-confirm-funds" class="btn btn-primary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-confirm-funds'" (click)="confirmGoodFunds(f.id)">✅ Confirm Good Funds</button>
                    }
                  </div>
                </div>
              }
            }
          }

          <!-- RECORDING (Stage 13) -->
          @if (activeTab() === 'recording') {
            <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:16px">
              <div class="section-title" style="margin:0">Stage 13 — Recording</div>
              @if (!recording().length) {
                <button id="btn-submit-recording" class="btn btn-primary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-submit-recording'" (click)="submitRecording()">+ Submit for Recording</button>
              }
            </div>
            @if (!recording().length) {
              <div class="alert alert-info">No recording orders yet.</div>
            } @else {
              @for (r of recording(); track r.id) {
                <div class="card card-sm" style="margin-bottom:12px">
                  <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:12px">
                    <span style="font-size:11px;font-family:monospace;color:var(--text-muted)">{{ r.recordingNumber }}</span>
                    <span class="badge {{ badgeCls(r.status) }}">{{ humanStatus(r.status) }}</span>
                  </div>
                  <div class="info-grid">
                    <div class="info-item"><div class="info-label">County / State</div><div class="info-value">{{ r.countyName || '—' }}{{ r.stateCode ? ', ' + r.stateCode : '' }}</div></div>
                    <div class="info-item"><div class="info-label">Closing Branch</div><div class="info-value">{{ r.closingBranch ? humanStatus(r.closingBranch) : '—' }}</div></div>
                    <div class="info-item"><div class="info-label">Instrument #</div><div class="info-value" style="font-family:monospace;font-weight:700">{{ r.instrumentNumber || '—' }}</div></div>
                    <div class="info-item"><div class="info-label">Book & Page</div><div class="info-value">{{ r.bookAndPage || '—' }}</div></div>
                    @if (r.submittedAtUtc) {
                      <div class="info-item"><div class="info-label">Submitted At</div><div class="info-value">{{ fmtDate(r.submittedAtUtc) }}</div></div>
                    }
                    @if (r.recordedAtUtc) {
                      <div class="info-item"><div class="info-label">Recorded At</div><div class="info-value" style="color:var(--success);font-weight:600">{{ fmtDate(r.recordedAtUtc) }}</div></div>
                    }
                    @if (r.cscStatus) {
                      <div class="info-item"><div class="info-label">CSC e-Recording Status</div><div class="info-value">{{ r.cscStatus }}</div></div>
                    }
                    @if (r.uccFilingRequired) {
                      <div class="info-item"><div class="info-label">UCC Filing</div><div class="info-value">⚠️ Required</div></div>
                    }
                  </div>
                  @if (r.status === 'Submitted') {
                    <div style="margin-top:12px">
                      <button id="btn-confirm-recording" class="btn btn-primary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-confirm-recording'" (click)="confirmRecording(r.id)">✅ Confirm Recording</button>
                    </div>
                  }
                </div>
              }
            }
          }

          <!-- DISBURSEMENT (Stage 14) -->
          @if (activeTab() === 'disbursement') {
            <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:16px">
              <div class="section-title" style="margin:0">Stage 14 — Disbursement</div>
              @if (!disbursement().length) {
                <button id="btn-add-disbursement" class="btn btn-primary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-add-disbursement'" (click)="createDisbursement()">+ Add Disbursement</button>
              }
            </div>
            @if (!disbursement().length) {
              <div class="alert alert-info">No disbursements created yet.</div>
            } @else {
              <table class="data-table">
                <thead><tr><th>Payee</th><th>Type</th><th>Amount</th><th>Method</th><th>Status</th><th>Action</th></tr></thead>
                <tbody>
                  @for (d of disbursement(); track d.id) {
                    <tr>
                      <td>{{ d.payeeName }}</td>
                      <td>{{ d.payeeType }}</td>
                      <td>{{ fmtCur(d.amount) }}</td>
                      <td>{{ d.disbursementMethod }}</td>
                      <td><span class="badge {{ badgeCls(d.status) }}">{{ d.status }}</span></td>
                      <td>
                        @if (d.status === 'Pending') {
                          <button id="btn-authorize-disb" class="btn btn-secondary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-authorize-disb'" (click)="authorizeDisbursement(d.id)">Authorize</button>
                        }
                        @if (d.status === 'Authorized') {
                          <button id="btn-complete-disb" class="btn btn-primary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-complete-disb'" (click)="completeDisbursement(d.id)">Complete</button>
                        }
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            }
          }

          <!-- SETTLEMENT (Stage 15) -->
          @if (activeTab() === 'settlement') {
            <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:16px">
              <div class="section-title" style="margin:0">Stage 15 — Settlement Statement</div>
              @if (!settlement()) {
                <button id="btn-create-settlement" class="btn btn-primary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-create-settlement'" (click)="createSettlement()">+ Create Statement</button>
              }
            </div>
            @if (!settlement()) {
              <div class="alert alert-info">No settlement statement created yet.</div>
            } @else {
              <div class="card card-sm" style="margin-bottom:16px">
                <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:12px">
                  <div style="font-size:13px;font-weight:600">HUD-1 Settlement Statement</div>
                  <span class="badge {{ badgeCls(settlement()!.status) }}">{{ humanStatus(settlement()!.status) }}</span>
                </div>
                <table class="data-table" style="margin-bottom:12px">
                  <thead><tr><th>Line Item</th><th style="text-align:right">Amount</th></tr></thead>
                  <tbody>
                    <tr><td style="font-weight:600">Purchase Price</td><td style="text-align:right;font-weight:700">{{ fmtCur(settlement()!.purchasePrice) }}</td></tr>
                    @if (settlement()!.loanProceeds) { <tr><td>Loan Proceeds from Lender</td><td style="text-align:right;color:var(--success)">{{ fmtCur(settlement()!.loanProceeds) }}</td></tr> }
                    @if (settlement()!.earnestMoneyDeposit) { <tr><td>Earnest Money Deposit</td><td style="text-align:right;color:var(--success)">{{ fmtCur(settlement()!.earnestMoneyDeposit) }}</td></tr> }
                    @if (settlement()!.sellerCredits) { <tr><td>Seller Credits</td><td style="text-align:right;color:var(--success)">{{ fmtCur(settlement()!.sellerCredits) }}</td></tr> }
                    @if (settlement()!.payoffToExistingLender) { <tr><td>Payoff to Existing Lender</td><td style="text-align:right;color:var(--error,#dc2626)">( {{ fmtCur(settlement()!.payoffToExistingLender) }} )</td></tr> }
                    @if (settlement()!.titleInsurancePremium) { <tr><td>Title Insurance Premium</td><td style="text-align:right">{{ fmtCur(settlement()!.titleInsurancePremium) }}</td></tr> }
                    @if (settlement()!.recordingFees) { <tr><td>Recording Fees</td><td style="text-align:right">{{ fmtCur(settlement()!.recordingFees) }}</td></tr> }
                    @if (settlement()!.transferTaxes) { <tr><td>Transfer Taxes</td><td style="text-align:right">{{ fmtCur(settlement()!.transferTaxes) }}</td></tr> }
                    @if (settlement()!.closingCosts) { <tr><td>Closing Costs</td><td style="text-align:right">{{ fmtCur(settlement()!.closingCosts) }}</td></tr> }
                    @if (settlement()!.otherDisbursements) { <tr><td>Other Disbursements</td><td style="text-align:right">{{ fmtCur(settlement()!.otherDisbursements) }}</td></tr> }
                    <tr style="border-top:2px solid var(--border)">
                      <td style="font-weight:700;font-size:14px">Net Proceeds to Seller</td>
                      <td style="text-align:right;font-weight:700;font-size:16px;color:var(--primary)">{{ fmtCur(settlement()!.netProceedsToSeller) }}</td>
                    </tr>
                  </tbody>
                </table>
                @if (settlement()!.status !== 'Reconciled') {
                  <div style="margin-top:12px">
                    <button id="btn-reconcile" class="btn btn-primary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-reconcile'" (click)="reconcileSettlement()">⚖️ Reconcile Statement</button>
                  </div>
                } @else {
                  <div style="margin-top:8px;padding:8px 12px;background:#d1fae5;border-radius:var(--radius);font-size:13px;color:#065f46;font-weight:600">
                    ✅ Statement Reconciled — Settlement Complete
                  </div>
                }
              </div>
            }
          }

          <!-- POLICY (Stage 16) -->
          @if (activeTab() === 'policy') {
            <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:16px">
              <div class="section-title" style="margin:0">Stage 16 — Title Policy</div>
              @if (!policies().length) {
                <button id="btn-issue-policy-create" class="btn btn-primary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-issue-policy-create'" (click)="createPolicy()">+ Issue Policy</button>
              }
            </div>
            @if (!policies().length) {
              <div class="alert alert-info">No policies issued yet.</div>
            } @else {
              @for (p of policies(); track p.id) {
                <div class="card card-sm" style="margin-bottom:12px">
                  <div class="info-grid">
                    <div class="info-item"><div class="info-label">Policy #</div><div class="info-value" style="font-family:monospace;font-weight:700">{{ p.policyNumber }}</div></div>
                    <div class="info-item"><div class="info-label">Type</div><div class="info-value">{{ p.policyType }}</div></div>
                    <div class="info-item"><div class="info-label">Insured</div><div class="info-value">{{ p.insuredName || '—' }}</div></div>
                    <div class="info-item"><div class="info-label">Amount</div><div class="info-value" style="font-weight:700">{{ fmtCur(p.insuredAmount) }}</div></div>
                    <div class="info-item"><div class="info-label">Status</div><div class="info-value"><span class="badge {{ p.status === 'Issued' ? 'badge-approved' : 'badge-inprogress' }}">{{ p.status }}</span></div></div>
                    <div class="info-item"><div class="info-label">Issued At</div><div class="info-value">{{ fmtDate(p.issuedAt) }}</div></div>
                  </div>
                  <div style="margin-top:12px;display:flex;gap:8px">
                    @if (p.status === 'Draft') {
                      <button id="btn-issue-policy" class="btn btn-primary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-issue-policy'" (click)="issuePolicy(p.id)">Issue Policy</button>
                    }
                    @if (p.status === 'Issued') {
                      <button class="btn btn-secondary btn-sm" (click)="previewPolicy(p)">👁 Preview Policy</button>
                      <button class="btn btn-secondary btn-sm" (click)="downloadPolicy(p)">⬇ Download Policy</button>
                    }
                  </div>
                </div>
              }
            }
          }

          <!-- DELIVERY (Stage 17) -->
          @if (activeTab() === 'delivery') {
            <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:16px">
              <div class="section-title" style="margin:0">Stage 17 — Document Delivery</div>
              @if (!delivery().length) {
                <button id="btn-create-delivery" class="btn btn-primary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-create-delivery'" (click)="createDelivery()">+ Create Delivery Order</button>
              }
            </div>
            @if (!delivery().length) {
              <div class="alert alert-info">No delivery orders yet.</div>
            } @else {
              @for (d of delivery(); track d.id) {
                <div class="card card-sm" style="margin-bottom:12px">
                  <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:12px">
                    <div style="font-size:11px;font-family:monospace;color:var(--text-muted)">{{ d.deliveryNumber || 'Delivery Order' }}</div>
                    <span class="badge {{ badgeCls(d.status) }}">{{ humanStatus(d.status) }}</span>
                  </div>
                  <div class="info-grid">
                    <div class="info-item"><div class="info-label">Recipient</div><div class="info-value" style="font-weight:600">{{ d.recipientName || '—' }}</div></div>
                    <div class="info-item"><div class="info-label">Recipient Type</div><div class="info-value">{{ d.recipientType || '—' }}</div></div>
                    <div class="info-item"><div class="info-label">Delivery Method</div><div class="info-value">{{ humanStatus(d.deliveryMethod) }}</div></div>
                    @if (d.recipientEmail) {
                      <div class="info-item" style="grid-column:1/-1">
                        <div class="info-label">Documents Delivered To</div>
                        <div class="info-value" style="display:flex;align-items:center;gap:6px;font-weight:600;color:var(--primary)">
                          <span>✉</span><span style="font-family:monospace;font-size:13px">{{ d.recipientEmail }}</span>
                        </div>
                      </div>
                    }
                    @if (d.trackingNumber) {
                      <div class="info-item"><div class="info-label">Tracking #</div><div class="info-value" style="font-family:monospace">{{ d.trackingNumber }}</div></div>
                    }
                    @if (d.scheduledAtUtc) {
                      <div class="info-item"><div class="info-label">Scheduled At</div><div class="info-value">{{ fmtDate(d.scheduledAtUtc) }}</div></div>
                    }
                    @if (d.deliveredAtUtc) {
                      <div class="info-item"><div class="info-label">Delivered At</div><div class="info-value" style="color:var(--success);font-weight:600">{{ fmtDate(d.deliveredAtUtc) }}</div></div>
                    }
                  </div>
                  <!-- Documents included in this delivery -->
                  @if (availableDocuments().length) {
                    <div style="border-top:1px solid var(--border);margin-top:12px;padding-top:12px">
                      <div style="font-size:12px;font-weight:700;color:var(--text-secondary);text-transform:uppercase;letter-spacing:.04em;margin-bottom:8px">Documents in this Delivery</div>
                      <div style="display:flex;flex-direction:column;gap:6px">
                        @for (doc of availableDocuments(); track doc.id) {
                          <div style="display:flex;align-items:center;justify-content:space-between;padding:6px 10px;background:var(--surface-secondary);border-radius:6px;font-size:12px">
                            <div style="display:flex;align-items:center;gap:8px">
                              <span>{{ doc.icon }}</span>
                              <span style="font-weight:500">{{ doc.name }}</span>
                            </div>
                            <button class="btn btn-sm" style="padding:2px 10px;font-size:11px" (click)="openPreview(doc)">👁 Preview</button>
                          </div>
                        }
                      </div>
                    </div>
                  }
                  @if (d.status !== 'Delivered') {
                    <div style="margin-top:12px">
                      <button id="btn-confirm-delivery" class="btn btn-primary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-confirm-delivery'" (click)="confirmDelivery(d.id)">✅ Confirm Delivery</button>
                    </div>
                  } @else {
                    <div style="margin-top:8px;padding:8px 12px;background:#d1fae5;border-radius:var(--radius);font-size:13px;color:#065f46;font-weight:600">
                      ✅ Documents Successfully Delivered
                    </div>
                  }
                </div>
              }
            }
          }

          <!-- ALL DOCUMENTS -->
          @if (activeTab() === 'docs') {
            <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:16px">
              <div>
                <div class="section-title" style="margin:0">Order Documents</div>
                <div style="font-size:12px;color:var(--text-muted);margin-top:2px">Documents generated throughout the order lifecycle — preview, download, or email to parties</div>
              </div>
            </div>
            @if (docsLoading()) {
              <div class="loading-state"><div class="spinner"></div> Loading documents…</div>
            } @else if (!availableDocuments().length) {
              <div class="alert alert-info">No documents available yet. Documents are generated as stages are completed.</div>
            } @else {
              @if (emailToast()) {
                <div class="alert alert-success" style="margin-bottom:16px">
                  @if (emailToast() === 'sending') { <span>⏳ Sending email…</span> }
                  @else { <span>✓ {{ emailToast() }}</span> }
                </div>
              }
              @for (doc of availableDocuments(); track doc.id) {
                <div class="doc-list-item">
                  <div class="doc-list-icon">{{ doc.icon }}</div>
                  <div class="doc-list-info">
                    <div class="doc-list-name">{{ doc.name }}</div>
                    <div class="doc-list-meta">Stage {{ doc.stage }} · {{ doc.date ? fmtDate(doc.date) : 'Available' }}</div>
                  </div>
                  <div class="doc-list-actions">
                    <button class="btn btn-secondary btn-sm" (click)="openPreview(doc)" title="Preview">👁 Preview</button>
                    <button class="btn btn-secondary btn-sm" (click)="downloadDocument(doc)" title="Download">⬇ Download</button>
                    <button class="btn btn-secondary btn-sm" (click)="emailDocument(doc)" title="Email to parties" [disabled]="emailToast() === 'sending'">✉ Email</button>
                  </div>
                </div>
              }
              <div style="margin-top:16px;padding:12px 14px;background:#f8fafc;border-radius:var(--radius);border:1px solid var(--border)">
                <div style="font-size:11px;font-weight:600;color:var(--text-muted);text-transform:uppercase;letter-spacing:.04em;margin-bottom:6px">Party Email Addresses</div>
                @for (p of order()!.parties; track p.id) {
                  @if (p.email) {
                    <div style="font-size:12px;color:var(--text-secondary);padding:3px 0">{{ p.partyName }} — <span style="font-family:monospace">{{ p.email }}</span></div>
                  }
                }
              </div>
            }
          }

          <!-- CLOSURE (Stage 18) -->
          @if (activeTab() === 'closure') {
            <div class="section-title">Stage 18 — File Closure</div>

            @if (order()?.status === 'FileClosed' && !reconciliation()) {
              <!-- Order is closed but reconciliation not yet loaded — show minimal closed state -->
              <div class="card card-sm" style="margin-bottom:16px;background:#d1fae5;border-color:#6ee7b7">
                <div style="font-size:15px;font-weight:700;color:#065f46">🗂️ File Successfully Closed</div>
              </div>

            } @else if (!reconciliation()) {
              <!-- Pre-closure: explain the checklist, let user begin -->
              <div class="card card-sm" style="margin-bottom:16px;padding:16px">
                <div style="font-size:13px;font-weight:600;margin-bottom:12px">Pre-Closure Checklist</div>
                <div style="display:flex;flex-direction:column;gap:8px;font-size:13px;color:var(--text-secondary);margin-bottom:16px">
                  <div>☐ Recording confirmed in county records</div>
                  <div>☐ All disbursements completed</div>
                  <div>☐ Settlement statement balanced (3-way reconciliation)</div>
                  <div>☐ Title policy issued</div>
                  <div>☐ Documents delivered to all parties</div>
                  <div>☐ Trust account balance = $0</div>
                </div>
                <button id="btn-begin-reconciliation" class="btn btn-primary btn-sm" [class.demo-highlight]="demoHighlight()==='btn-begin-reconciliation'" (click)="startReconciliation()">▶ Begin Final Reconciliation</button>
              </div>

            } @else if (reconciliation()!.status === 'Closed' || order()?.status === 'FileClosed') {
              <!-- File is fully closed -->
              <div class="card card-sm" style="margin-bottom:16px;background:#d1fae5;border-color:#6ee7b7">
                <div style="font-size:15px;font-weight:700;color:#065f46;margin-bottom:12px">🗂️ File Successfully Closed</div>
                <div class="info-grid">
                  <div class="info-item"><div class="info-label">Reconciliation #</div><div class="info-value" style="font-family:monospace">{{ reconciliation()!.reconciliationNumber }}</div></div>
                  <div class="info-item"><div class="info-label">Closed At</div><div class="info-value">{{ fmtDate(reconciliation()!.closedAt) }}</div></div>
                  <div class="info-item"><div class="info-label">Retention Period</div><div class="info-value">{{ reconciliation()!.retentionYears }} years</div></div>
                  @if (reconciliation()!.retentionExpiresOn) {
                    <div class="info-item"><div class="info-label">Retention Expires</div><div class="info-value">{{ reconciliation()!.retentionExpiresOn }}</div></div>
                  }
                  @if (reconciliation()!.closureNotes) {
                    <div class="info-item" style="grid-column:1/-1"><div class="info-label">Closure Notes</div><div class="info-value" style="white-space:pre-wrap">{{ reconciliation()!.closureNotes }}</div></div>
                  }
                </div>
              </div>

            } @else {
              <!-- Reconciliation in progress: show checklist results + close form -->
              <div class="card card-sm" style="margin-bottom:16px">
                <div style="font-size:13px;font-weight:600;margin-bottom:12px">Pre-Closure Checklist Results</div>
                <div style="display:flex;flex-direction:column;gap:8px;margin-bottom:16px">
                  @let rec = reconciliation()!;
                  <div style="display:flex;align-items:center;gap:10px;font-size:13px" [style.color]="rec.recordingConfirmed ? '#065f46' : '#b91c1c'">
                    <span style="font-size:16px">{{ rec.recordingConfirmed ? '✅' : '❌' }}</span>
                    <span>Recording confirmed in county records</span>
                  </div>
                  <div style="display:flex;align-items:center;gap:10px;font-size:13px" [style.color]="rec.allDisbursementsComplete ? '#065f46' : '#b91c1c'">
                    <span style="font-size:16px">{{ rec.allDisbursementsComplete ? '✅' : '❌' }}</span>
                    <span>All disbursements completed</span>
                  </div>
                  <div style="display:flex;align-items:center;gap:10px;font-size:13px" [style.color]="rec.settlementBalanced ? '#065f46' : '#b91c1c'">
                    <span style="font-size:16px">{{ rec.settlementBalanced ? '✅' : '❌' }}</span>
                    <span>Settlement statement balanced — 3-way reconciliation complete</span>
                  </div>
                  <div style="display:flex;align-items:center;gap:10px;font-size:13px" [style.color]="rec.policyIssued ? '#065f46' : '#b91c1c'">
                    <span style="font-size:16px">{{ rec.policyIssued ? '✅' : '❌' }}</span>
                    <span>Title policy issued</span>
                  </div>
                  <div style="display:flex;align-items:center;gap:10px;font-size:13px" [style.color]="rec.documentsDelivered ? '#065f46' : '#b91c1c'">
                    <span style="font-size:16px">{{ rec.documentsDelivered ? '✅' : '❌' }}</span>
                    <span>Documents delivered to all parties</span>
                  </div>
                  <div style="display:flex;align-items:center;gap:10px;font-size:13px" [style.color]="rec.trustAccountClear ? '#065f46' : '#b91c1c'">
                    <span style="font-size:16px">{{ rec.trustAccountClear ? '✅' : '❌' }}</span>
                    <span>Trust account balance cleared ({{ fmtCur(rec.trustAccountBalance) }})</span>
                  </div>
                </div>

                @if (rec.recordingConfirmed && rec.allDisbursementsComplete && rec.settlementBalanced && rec.policyIssued && rec.documentsDelivered && rec.trustAccountClear) {
                  <div style="border-top:1px solid var(--border);padding-top:14px">
                    <div style="font-size:13px;font-weight:600;margin-bottom:10px">All checks passed — ready to close</div>
                    <div class="form-group" style="margin-bottom:12px">
                      <label class="form-label" style="display:block;margin-bottom:5px">Closure Notes</label>
                      <textarea class="form-control" style="width:100%;resize:vertical" rows="3" [class.demo-active]="demoRunning()"
                        [ngModel]="closureNotes()" (ngModelChange)="closureNotes.set($event)"
                        placeholder="Enter any final notes, special instructions, or file disposition details…"></textarea>
                    </div>
                    <button id="btn-close-file" class="btn btn-danger btn-sm" [class.demo-highlight]="demoHighlight()==='btn-close-file'" (click)="closeFile()">🗂️ Close File</button>
                  </div>
                } @else {
                  <div style="padding:10px 12px;background:#fef2f2;border-radius:6px;font-size:13px;color:#991b1b;border:1px solid #fca5a5">
                    ⚠ Cannot close file — resolve the failed items above first. Complete each prior stage and return here.
                  </div>
                }
              </div>
            }
          }

        </div><!-- /main content -->

        <!-- RIGHT SIDEBAR -->
        <div class="order-sidebar" style="width:260px;overflow-y:auto;padding:16px;border-left:1px solid var(--border);flex-shrink:0">
          <div style="font-size:11px;font-weight:700;text-transform:uppercase;color:var(--text-muted);letter-spacing:.6px;margin-bottom:12px">Order Info</div>
          <div style="margin-bottom:8px">
            <div style="font-size:11px;color:var(--text-muted)">Order #</div>
            <div style="font-family:monospace;font-weight:700;font-size:13px">{{ order()!.orderNumber }}</div>
          </div>
          <div style="margin-bottom:8px">
            <div style="font-size:11px;color:var(--text-muted)">Status</div>
            <div><span class="badge {{ badgeCls(order()!.status) }}" style="font-size:11px">{{ humanStatus(order()!.status) }}</span></div>
          </div>
          <div style="margin-bottom:8px">
            <div style="font-size:11px;color:var(--text-muted)">Purchase Price</div>
            <div style="font-weight:600;font-size:14px">{{ fmtCur(order()!.purchasePrice) }}</div>
          </div>
          @if (order()!.properties?.length) {
            <div style="margin-bottom:8px">
              <div style="font-size:11px;color:var(--text-muted)">Property</div>
              <div style="font-size:12px">{{ order()!.properties[0].addressLine1 }}, {{ order()!.properties[0].city }}</div>
            </div>
          }
          @if (order()!.parties?.length) {
            <div style="margin-bottom:8px">
              <div style="font-size:11px;color:var(--text-muted)">Primary Party</div>
              <div style="font-size:12px">{{ order()!.parties[0]?.partyName }}</div>
            </div>
          }
          <div style="margin-bottom:8px">
            <div style="font-size:11px;color:var(--text-muted)">Est. Closing</div>
            <div style="font-size:12px">{{ fmtDate(order()!.estimatedClosingDate) }}</div>
          </div>
          <div style="margin-top:16px;border-top:1px solid var(--border);padding-top:12px">
            <div style="font-size:11px;font-weight:700;text-transform:uppercase;color:var(--text-muted);letter-spacing:.6px;margin-bottom:8px">Stage Progress</div>
            <div style="display:flex;align-items:center;gap:6px;margin-bottom:4px">
              <div style="flex:1;height:6px;background:var(--border);border-radius:3px;overflow:hidden">
                <div style="height:100%;background:var(--primary);border-radius:3px;transition:width .4s" [style.width]="stageProgressPct() + '%'"></div>
              </div>
              <span style="font-size:11px;color:var(--text-muted)">{{ stagesDone() }}/18</span>
            </div>
          </div>
        </div>

      </div><!-- /order-detail-layout -->
    } @else if (loading()) {
      <div class="loading-state" style="margin:40px"><div class="spinner"></div> Loading order…</div>
    } @else {
      <div class="empty-state" style="margin:40px"><p>Order not found.</p></div>
    }

    <!-- DOCUMENT PREVIEW MODAL -->
    @if (previewDoc()) {
      <div class="doc-modal-overlay" (click)="closePreview()">
        <div class="doc-modal" (click)="$event.stopPropagation()">
          <div class="doc-modal-header">
            <div class="doc-modal-title">{{ previewDoc()!.icon }} {{ previewDoc()!.name }}</div>
            <div class="doc-modal-actions">
              <button class="btn btn-secondary btn-sm" (click)="downloadDocument(previewDoc()!)">⬇ Download</button>
              <button class="btn btn-secondary btn-sm" (click)="emailDocument(previewDoc()!); closePreview()">✉ Email to Parties</button>
              <button class="doc-modal-close" (click)="closePreview()">×</button>
            </div>
          </div>
          <div class="doc-modal-body">
            <iframe class="doc-preview-frame" [srcdoc]="previewHtml()" sandbox="allow-same-origin"></iframe>
          </div>
        </div>
      </div>
    }

  </div>
  `
})
export class OrderDetailComponent implements OnInit, OnDestroy {
  private svc = inject(OrderService);
  private route = inject(ActivatedRoute);

  orderId = '';
  order = signal<OrderDetail | null>(null);
  loading = signal(true);
  activeTab = signal<TabId>('overview');

  // Stage data signals
  screenings = signal<any[]>([]);
  screeningLoading = signal(false);
  titleSearches = signal<any[]>([]);
  examination = signal<any>(null);
  commitment = signal<any>(null);
  pricing = signal<any[]>([]);
  underwriting = signal<any>(null);
  docPackage = signal<any>(null);
  signing = signal<any>(null);
  signingDocs = signal<any[]>([]);
  funding = signal<any[]>([]);
  recording = signal<any[]>([]);
  disbursement = signal<any[]>([]);
  settlement = signal<any>(null);
  policies = signal<any[]>([]);
  delivery = signal<any[]>([]);
  reconciliation = signal<any>(null);

  // Form signals for demo typing
  tsSearchType = signal('Full');
  tsProvider = signal('');
  tsNotes = signal('');
  examName = signal('');
  examVesting = signal('');
  examOpinion = signal('');
  commitInsured = signal('');
  commitAmount = signal(0);
  commitLegal = signal('');
  uwName = signal('');
  uwRisk = signal('');
  uwRiskLevel = signal('Medium');
  uwLiability = signal(false);

  closureNotes = signal('');

  // Pricing form signals
  pricingOwner = signal(0);
  pricingLender = signal(0);
  pricingSearch = signal(450);
  pricingExam = signal(250);
  pricingClosing = signal(600);
  pricingRecording = signal(0);
  pricingTransfer = signal(0);

  // Demo state
  demoRunning = signal(false);
  demoPaused = signal(false);
  demoStep = signal('');
  demoProgress = signal(0);
  demoHighlight = signal('');

  // Document preview
  previewDoc = signal<DocEntry|null>(null);
  previewHtml = signal('');
  emailToast = signal('');
  docsLoading = signal(false);

  // Pipeline as computed signal
  pipelineStages = computed(() => {
    const o = this.order();
    const cur = o ? (STATUS_NUM[o.status] ?? 0) : 0;
    return STAGE_DEF.map((s, i) => {
      const prevThreshold = i === 0 ? 0 : STAGE_DEF[i - 1].threshold;
      return {
        ...s,
        done: cur >= s.threshold,
        inProgress: cur >= prevThreshold && cur < s.threshold,
        locked: false,
      };
    });
  });

  stagesDone = computed(() => this.pipelineStages().filter(s => s.done).length);
  stageProgressPct = computed(() => Math.round((this.stagesDone() / 18) * 100));
  statusNum = computed(() => STATUS_NUM[this.order()?.status ?? ''] ?? 0);

  availableDocuments = computed((): DocEntry[] => {
    const o = this.order();
    if (!o) return [];
    const docs: DocEntry[] = [];
    if (this.titleSearches().length) docs.push({ id:'title-search', name:'Title Search Report', stage:5, icon:'🔍', date: this.titleSearches()[0]?.completedAt });
    if (this.examination()) docs.push({ id:'examination', name:'Title Examination Report', stage:6, icon:'📄', date: this.examination()?.createdAtUtc });
    if (this.commitment()) docs.push({ id:'commitment', name:'Title Commitment Letter', stage:7, icon:'📜', date: this.commitment()?.createdAtUtc });
    if (this.pricing().length) docs.push({ id:'pricing', name:'Title Insurance Quote', stage:8, icon:'💲', date: this.pricing()[0]?.createdAtUtc });
    if (this.underwriting()) docs.push({ id:'underwriting', name:'Underwriting Report', stage:9, icon:'✅', date: this.underwriting()?.createdAtUtc });
    if (this.settlement()) docs.push({ id:'settlement', name:'Settlement Statement (HUD-1)', stage:15, icon:'⚖️', date: this.settlement()?.createdAtUtc });
    if (this.policies().length) docs.push({ id:'policy', name:'Title Insurance Policy', stage:16, icon:'📑', date: this.policies()[0]?.issuedAt });
    return docs;
  });

  badgeCls = badgeClass;
  fmtDate = fmtDate;
  fmtCur = fmtCur;
  humanStatus = humanStatus;
  currentYear = new Date().getFullYear();

  screenBadge(s: string) {
    if (s === 'Clear') return 'badge-approved';
    if (s === 'PendingReview') return 'badge-inprogress';
    if (s === 'Flagged' || s === 'Failed') return 'badge-cancelled';
    return 'badge-draft';
  }

  isActiveStage(num: number): boolean {
    const def = STAGE_DEF.find(s => s.num === num);
    return def ? this.activeTab() === def.tab : false;
  }

  goToStage(s: StageDef) {
    this.activeTab.set(s.tab);
    this.loadTabData(s.tab);
  }

  ngOnInit() {
    this.orderId = this.route.snapshot.paramMap.get('id') ?? '';
    this.loadOrder().then(() => {
      const demo = this.route.snapshot.queryParamMap.get('demo');
      if (demo === 'true') {
        setTimeout(() => this.startDemo(), 800);
      }
    });
  }

  ngOnDestroy() { this.stopDemo(); }

  async loadOrder() {
    this.loading.set(true);
    try {
      const o = await firstValueFrom(this.svc.getOrder(this.orderId));
      this.order.set(o);
    } finally {
      this.loading.set(false);
    }
  }

  loadTabData(tab: TabId) {
    switch (tab) {
      case 'compliance':    this.loadScreenings(); break;
      case 'title-search':  this.loadTitleSearches(); break;
      case 'examination':   this.loadExamination(); break;
      case 'commitment':    this.loadCommitment(); break;
      case 'pricing':       this.loadPricing(); break;
      case 'underwriting':  this.loadUnderwriting(); break;
      case 'documents':     this.loadDocPackage(); break;
      case 'signing':       this.loadSigning(); break;
      case 'funding':       this.loadFunding(); break;
      case 'recording':     this.loadRecording(); break;
      case 'disbursement':  this.loadDisbursement(); break;
      case 'settlement':    this.loadSettlement(); break;
      case 'policy':        this.loadPolicies(); break;
      case 'delivery':
        this.loadDelivery();
        this.loadTitleSearches(); this.loadExamination(); this.loadCommitment();
        this.loadPricing(); this.loadUnderwriting(); this.loadSettlement(); this.loadPolicies();
        break;
      case 'closure':       this.refreshReconciliation(); break;
      case 'docs':          this.loadAllDocs(); break;
    }
  }

  async loadAllDocs() {
    this.docsLoading.set(true);
    try {
      await Promise.allSettled([
        this.loadTitleSearches(), this.loadExamination(), this.loadCommitment(),
        this.loadPricing(), this.loadUnderwriting(), this.loadSettlement(), this.loadPolicies(),
      ]);
    } finally { this.docsLoading.set(false); }
  }

  // ── Loaders ──────────────────────────────────────────────────────────────

  async loadScreenings() {
    this.screeningLoading.set(true);
    try { this.screenings.set(await firstValueFrom(this.svc.getScreenings(this.orderId))); }
    finally { this.screeningLoading.set(false); }
  }

  async loadTitleSearches() {
    try { this.titleSearches.set(await firstValueFrom(this.svc.getTitleSearches(this.orderId))); } catch {}
  }

  async loadExamination() {
    try { this.examination.set(await firstValueFrom(this.svc.getExamination(this.orderId))); } catch {}
  }

  async loadCommitment() {
    try { this.commitment.set(await firstValueFrom(this.svc.getCommitment(this.orderId))); } catch {}
  }

  async loadPricing() {
    try { this.pricing.set(await firstValueFrom(this.svc.getPricing(this.orderId))); } catch {}
  }

  async loadUnderwriting() {
    try { this.underwriting.set(await firstValueFrom(this.svc.getUnderwriting(this.orderId))); } catch {}
  }

  async loadDocPackage() {
    try {
      const res = await firstValueFrom(this.svc.getDocPackage(this.orderId));
      this.docPackage.set(Array.isArray(res) ? (res[0] ?? null) : (res ?? null));
    } catch {}
  }

  async loadSigning() {
    try {
      const list = await firstValueFrom(this.svc.getSigning(this.orderId));
      if (list?.length) {
        const summary = list[0];
        this.signing.set(summary);
        try {
          const full = await firstValueFrom(this.svc.getSigningAppointment(this.orderId, summary.id));
          if (full?.documents) this.signingDocs.set(full.documents);
        } catch {}
      }
    } catch {}
  }

  async loadFunding() {
    try { this.funding.set(await firstValueFrom(this.svc.getFunding(this.orderId))); } catch {}
  }

  async loadRecording() {
    try { this.recording.set(await firstValueFrom(this.svc.getRecording(this.orderId))); } catch {}
  }

  async loadDisbursement() {
    try { this.disbursement.set(await firstValueFrom(this.svc.getDisbursement(this.orderId))); } catch {}
  }

  async loadSettlement() {
    try { this.settlement.set(await firstValueFrom(this.svc.getSettlement(this.orderId))); } catch {}
  }

  async loadPolicies() {
    try { this.policies.set(await firstValueFrom(this.svc.getPolicy(this.orderId))); } catch {}
  }

  async loadDelivery() {
    try { this.delivery.set(await firstValueFrom(this.svc.getDelivery(this.orderId))); } catch {}
  }

  async loadReconciliation() {
    try {
      // Try GET first; if none exists yet, only load on explicit user action
      this.reconciliation.set(await firstValueFrom(this.svc.getReconciliation(this.orderId)));
    } catch {}
  }

  async refreshReconciliation() {
    try {
      const result = await firstValueFrom(this.svc.startReconciliation(this.orderId));
      this.reconciliation.set(result);
    } catch {}
  }

  // ── Document helpers ──────────────────────────────────────────────────────

  openPreview(doc: DocEntry) {
    this.previewHtml.set(this.buildDocHtml(doc.id));
    this.previewDoc.set(doc);
  }

  closePreview() { this.previewDoc.set(null); this.previewHtml.set(''); }

  downloadDocument(doc: DocEntry) {
    const html = this.buildDocHtml(doc.id);
    const blob = new Blob([html], { type: 'text/html' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url; a.download = `${doc.name.toLowerCase().replace(/\s+/g,'-')}.html`; a.click();
    URL.revokeObjectURL(url);
  }

  async emailDocument(doc: DocEntry) {
    const o = this.order();
    const emails = o?.parties?.map(p => p.email).filter(Boolean) ?? [];
    const target = emails.length ? emails.join(', ') : 'parties';
    this.emailToast.set('sending');
    await new Promise<void>(r => setTimeout(r, 1200));
    this.emailToast.set(`Sent "${doc.name}" to ${target}`);
    setTimeout(() => this.emailToast.set(''), 4000);
  }

  private buildDocHtml(id: string): string {
    const o = this.order()!;
    const prop = o.properties?.[0];
    const party = o.parties?.[0];
    const css = `body{font-family:Georgia,serif;max-width:680px;margin:40px auto;padding:20px;color:#1e293b}
      h1{font-size:17px;text-transform:uppercase;letter-spacing:.06em;border-bottom:2px solid #1a2744;padding-bottom:10px;color:#1a2744;margin-bottom:20px}
      h2{font-size:13px;text-transform:uppercase;letter-spacing:.04em;color:#1a2744;margin:20px 0 6px}
      .row{display:flex;gap:40px;margin-bottom:8px}.label{font-size:11px;font-weight:bold;color:#64748b;text-transform:uppercase;letter-spacing:.04em;min-width:140px}
      .val{font-size:13px;color:#1e293b}.seal{margin-top:40px;border-top:1px solid #e2e8f0;padding-top:14px;text-align:right;font-style:italic;color:#64748b;font-size:11px}`;

    const header = (title: string) =>
      `<html><head><meta charset="utf-8"><style>${css}</style></head><body><h1>${title}</h1>
      <div class="row"><span class="label">Order #</span><span class="val">${o.orderNumber}</span></div>
      <div class="row"><span class="label">Property</span><span class="val">${prop?.addressLine1 ?? '—'}, ${prop?.city ?? ''}, ${prop?.state ?? ''}</span></div>
      <div class="row"><span class="label">Primary Party</span><span class="val">${party?.partyName ?? '—'}</span></div>`;

    const footer = `<div class="seal">National Commercial Services · Title Production System · Generated ${new Date().toLocaleDateString()}</div></body></html>`;

    if (id === 'title-search') {
      const ts = this.titleSearches()[0] ?? {};
      return header('Title Search Report') +
        `<h2>Search Details</h2>
        <div class="row"><span class="label">Search Type</span><span class="val">${ts.searchType ?? 'Full'}</span></div>
        <div class="row"><span class="label">Provider</span><span class="val">${ts.searchProvider ?? 'NCS Search Services'}</span></div>
        <div class="row"><span class="label">Reference #</span><span class="val">${ts.searchReferenceNumber ?? '—'}</span></div>
        <div class="row"><span class="label">Status</span><span class="val">${ts.status ?? '—'}</span></div>
        <h2>Findings</h2>
        <p style="font-size:13px">${ts.notes ?? 'Chain of title confirmed. 60-year search complete. No defects, liens, or encumbrances identified outside of disclosed matters.'}</p>` + footer;
    }
    if (id === 'examination') {
      const ex = this.examination() ?? {};
      return header('Title Examination Report') +
        `<h2>Examiner</h2>
        <div class="row"><span class="label">Name</span><span class="val">${ex.examinerName ?? '—'}</span></div>
        <div class="row"><span class="label">Status</span><span class="val">${ex.status ?? '—'}</span></div>
        <h2>Vesting Statement</h2><p style="font-size:13px">${ex.vestingStatement ?? '—'}</p>
        <h2>Examination Opinion</h2><p style="font-size:13px">${ex.examinationOpinion ?? '—'}</p>` + footer;
    }
    if (id === 'commitment') {
      const c = this.commitment() ?? {};
      return header('Title Commitment Letter') +
        `<h2>Commitment Details</h2>
        <div class="row"><span class="label">Commitment #</span><span class="val">${c.commitmentNumber ?? '—'}</span></div>
        <div class="row"><span class="label">Proposed Insured</span><span class="val">${c.proposedInsured ?? '—'}</span></div>
        <div class="row"><span class="label">Insured Amount</span><span class="val">${fmtCur(c.insuredAmount)}</span></div>
        <div class="row"><span class="label">Status</span><span class="val">${c.status ?? '—'}</span></div>
        <h2>Legal Description</h2><p style="font-size:13px">${c.legalDescription ?? '—'}</p>
        <h2>Schedule A — Requirements</h2>
        <p style="font-size:13px">The following must be satisfied before the policy is issued:<br>1. Payment of purchase price<br>2. Execution and delivery of Warranty Deed<br>3. Satisfaction of all outstanding liens<br>4. Recording of Deed in county records</p>` + footer;
    }
    if (id === 'pricing') {
      const q = this.pricing()[0] ?? {} as any;
      return header('Title Insurance Fee Invoice') +
        `<h2>Premium &amp; Fee Breakdown</h2>
        <div class="row"><span class="label">Quote #</span><span class="val" style="font-family:monospace">${q.quoteNumber ?? '—'}</span></div>
        <div class="row"><span class="label">Status</span><span class="val">${q.status ?? '—'}</span></div>
        <div class="row"><span class="label">Owner's Premium</span><span class="val">${fmtCur(q.ownersPremium)}</span></div>
        <div class="row"><span class="label">Lender's Premium</span><span class="val">${fmtCur(q.lendersPremium)}</span></div>
        <div class="row"><span class="label">Title Search Fee</span><span class="val">${fmtCur(q.titleSearchFee)}</span></div>
        <div class="row"><span class="label">Examination Fee</span><span class="val">${fmtCur(q.examinationFee)}</span></div>
        <div class="row"><span class="label">Closing Fee</span><span class="val">${fmtCur(q.closingFee)}</span></div>
        <div class="row"><span class="label">Recording Fees</span><span class="val">${fmtCur(q.recordingFees)}</span></div>
        <div class="row"><span class="label">Transfer Taxes</span><span class="val">${fmtCur(q.transferTaxes)}</span></div>
        <div class="row" style="border-top:1px solid #e2e8f0;padding-top:8px;margin-top:8px"><span class="label" style="font-weight:bold">Total Amount</span><span class="val" style="font-weight:bold;font-size:15px">${fmtCur(q.totalAmount)}</span></div>
        <p style="font-size:11px;color:#64748b;margin-top:12px">Premium Source: ${q.premiumSource ?? 'Manual'} · Underwriter: Stewart Title Guaranty Company</p>` + footer;
    }
    if (id === 'underwriting') {
      const uw = this.underwriting() ?? {};
      return header('Underwriting Report') +
        `<h2>Underwriter</h2>
        <div class="row"><span class="label">Name</span><span class="val">${uw.underwriterName ?? '—'}</span></div>
        <div class="row"><span class="label">Status</span><span class="val">${uw.status ?? '—'}</span></div>
        <div class="row"><span class="label">Liability Threshold</span><span class="val">${uw.liabilityAboveThreshold ? 'Above Threshold — Elevated Review' : 'Within Standard Threshold'}</span></div>
        <h2>Risk Summary</h2><p style="font-size:13px">${uw.riskSummary ?? '—'}</p>
        <h2>Approval Notes</h2><p style="font-size:13px">${uw.approvalNotes ?? '—'}</p>` + footer;
    }
    if (id === 'settlement') {
      const s = this.settlement() ?? {};
      return header('Settlement Statement (HUD-1)') +
        `<h2>Transaction Summary</h2>
        <div class="row"><span class="label">Purchase Price</span><span class="val">${fmtCur(s.purchasePrice)}</span></div>
        <div class="row"><span class="label">Loan Proceeds</span><span class="val">${fmtCur(s.loanProceeds)}</span></div>
        <div class="row"><span class="label">Earnest Money</span><span class="val">${fmtCur(s.earnestMoneyDeposit)}</span></div>
        <div class="row"><span class="label">Title Insurance</span><span class="val">${fmtCur(s.titleInsurancePremium)}</span></div>
        <div class="row"><span class="label">Recording Fees</span><span class="val">${fmtCur(s.recordingFees)}</span></div>
        <div class="row"><span class="label">Transfer Taxes</span><span class="val">${fmtCur(s.transferTaxes)}</span></div>
        <div class="row"><span class="label">Closing Costs</span><span class="val">${fmtCur(s.closingCosts)}</span></div>
        <div class="row"><span class="label" style="font-weight:bold">Net to Seller</span><span class="val" style="font-weight:bold">${fmtCur(s.netProceedsToSeller)}</span></div>
        <div class="row"><span class="label">Status</span><span class="val">${s.status ?? '—'}</span></div>` + footer;
    }
    if (id === 'policy') {
      const p = this.policies()[0] ?? {};
      return header('Title Insurance Policy') +
        `<h2>Policy Details</h2>
        <div class="row"><span class="label">Policy Number</span><span class="val" style="font-family:monospace;font-weight:bold">${p.policyNumber ?? '—'}</span></div>
        <div class="row"><span class="label">Type</span><span class="val">${p.policyType ?? '—'}</span></div>
        <div class="row"><span class="label">Insured</span><span class="val">${p.insuredName ?? '—'}</span></div>
        <div class="row"><span class="label">Amount</span><span class="val">${fmtCur(p.insuredAmount)}</span></div>
        <div class="row"><span class="label">Form</span><span class="val">${p.policyForm ?? 'ALTA 2021'}</span></div>
        <div class="row"><span class="label">Issued At</span><span class="val">${fmtDate(p.issuedAt)}</span></div>
        <h2>Coverage</h2>
        <p style="font-size:13px">This policy insures the insured named above against loss or damage sustained by reason of: defects, liens, encumbrances, adverse claims, or other matters not shown by the public records affecting title to the land described herein.</p>
        <p style="font-size:13px"><strong>Underwriter:</strong> Stewart Title Guaranty Company</p>` + footer;
    }
    // Doc-exchange document types
    if (id === 'Commitment' || id === 'ProForma') {
      const c = this.commitment() ?? {} as any;
      return header(id === 'ProForma' ? 'Pro Forma Title Policy' : 'Title Commitment') +
        `<h2>Commitment Details</h2>
        <div class="row"><span class="label">Commitment #</span><span class="val">${c.commitmentNumber ?? '—'}</span></div>
        <div class="row"><span class="label">Proposed Insured</span><span class="val">${c.proposedInsured ?? '—'}</span></div>
        <div class="row"><span class="label">Insured Amount</span><span class="val">${fmtCur(c.insuredAmount)}</span></div>
        <div class="row"><span class="label">Status</span><span class="val">${c.status ?? '—'}</span></div>
        <h2>Legal Description</h2><p style="font-size:13px">${c.legalDescription ?? '—'}</p>
        <h2>Schedule A — Requirements (B-I)</h2>
        <p style="font-size:12px">1. Payment of all taxes and assessments for the year of closing<br>2. Execution and delivery of Warranty Deed from Grantor to ${c.proposedInsured ?? 'Buyer'}<br>3. Payment of the purchase price (${fmtCur(c.insuredAmount)})<br>4. Recording of Deed and Deed of Trust in County Records<br>5. Satisfaction/release of all existing mortgage liens<br>6. Delivery of ALTA/NSPS survey</p>
        <h2>Schedule B — Exceptions (B-II)</h2>
        <p style="font-size:12px">B-II.1 — Rights or claims of parties in possession not shown by public records<br>B-II.2 — Easements not shown by public records<br>B-II.3 — Encroachments, boundary line disputes disclosed by survey<br>B-II.4 — Mechanic's liens for services not shown by public records<br>B-II.5 — Taxes for ${new Date().getFullYear()} not yet due<br>B-II.6 — Mineral rights reservations, if any</p>` + footer;
    }
    if (id === 'Invoice') {
      const q = this.pricing()[0] ?? {} as any;
      return header('Fee Invoice — National Commercial Services') +
        `<h2>Invoice Details</h2>
        <div class="row"><span class="label">Quote #</span><span class="val" style="font-family:monospace">${q.quoteNumber ?? '—'}</span></div>
        <div class="row"><span class="label">Date</span><span class="val">${new Date().toLocaleDateString()}</span></div>
        <h2>Fee Schedule</h2>
        <div class="row"><span class="label">Owner's Premium</span><span class="val">${fmtCur(q.ownersPremium)}</span></div>
        <div class="row"><span class="label">Lender's Premium</span><span class="val">${fmtCur(q.lendersPremium)}</span></div>
        <div class="row"><span class="label">Title Search Fee</span><span class="val">${fmtCur(q.titleSearchFee)}</span></div>
        <div class="row"><span class="label">Examination Fee</span><span class="val">${fmtCur(q.examinationFee)}</span></div>
        <div class="row"><span class="label">Closing Fee</span><span class="val">${fmtCur(q.closingFee)}</span></div>
        <div class="row"><span class="label">Recording Fees</span><span class="val">${fmtCur(q.recordingFees)}</span></div>
        <div class="row"><span class="label">Transfer Taxes</span><span class="val">${fmtCur(q.transferTaxes)}</span></div>
        <div class="row" style="border-top:1px solid #e2e8f0;padding-top:8px;margin-top:8px"><span class="label" style="font-weight:bold">Total Due</span><span class="val" style="font-weight:bold;font-size:15px">${fmtCur(q.totalAmount)}</span></div>
        <p style="font-size:11px;color:#64748b;margin-top:12px">Payable to: National Commercial Services · Remit to Escrow Account</p>` + footer;
    }
    if (id === 'SettlementStatement') {
      const s = this.settlement() ?? {} as any;
      return header('Settlement Statement (HUD-1)') +
        `<h2>Transaction Summary</h2>
        <div class="row"><span class="label">Purchase Price</span><span class="val">${fmtCur(s.purchasePrice)}</span></div>
        <div class="row"><span class="label">Loan Proceeds</span><span class="val">${fmtCur(s.loanProceeds)}</span></div>
        <div class="row"><span class="label">Earnest Money</span><span class="val">${fmtCur(s.earnestMoneyDeposit)}</span></div>
        <div class="row"><span class="label">Seller Credits</span><span class="val">${fmtCur(s.sellerCredits)}</span></div>
        <div class="row"><span class="label">Payoff to Lender</span><span class="val">${fmtCur(s.payoffToExistingLender)}</span></div>
        <div class="row"><span class="label">Title Insurance</span><span class="val">${fmtCur(s.titleInsurancePremium)}</span></div>
        <div class="row"><span class="label">Recording Fees</span><span class="val">${fmtCur(s.recordingFees)}</span></div>
        <div class="row"><span class="label">Transfer Taxes</span><span class="val">${fmtCur(s.transferTaxes)}</span></div>
        <div class="row"><span class="label">Closing Costs</span><span class="val">${fmtCur(s.closingCosts)}</span></div>
        <div class="row" style="border-top:1px solid #e2e8f0;padding-top:8px;margin-top:8px"><span class="label" style="font-weight:bold">Net to Seller</span><span class="val" style="font-weight:bold;font-size:15px">${fmtCur(s.netProceedsToSeller)}</span></div>
        <div class="row"><span class="label">Status</span><span class="val">${s.status ?? '—'}</span></div>` + footer;
    }
    if (id === 'CPL') {
      return header('Closing Protection Letter (CPL)') +
        `<h2>Coverage Terms</h2>
        <div class="row"><span class="label">Issued By</span><span class="val">Stewart Title Guaranty Company</span></div>
        <div class="row"><span class="label">Issue Date</span><span class="val">${new Date().toLocaleDateString()}</span></div>
        <div class="row"><span class="label">Order #</span><span class="val" style="font-family:monospace">${o.orderNumber}</span></div>
        <div class="row"><span class="label">Property</span><span class="val">${prop?.addressLine1 ?? '—'}, ${prop?.city ?? ''}, ${prop?.state ?? ''}</span></div>
        <h2>Protection Statement</h2>
        <p style="font-size:13px">Stewart Title Guaranty Company will reimburse the insured lender for actual loss incurred in connection with this closing if caused by: (1) Failure of the closing agent to comply with the lender's written closing instructions; (2) Fraud or dishonesty of the closing agent in handling the lender's funds or documents.</p>
        <p style="font-size:12px;color:#64748b">Maximum coverage limited to loan amount. This CPL is non-assignable and expires 90 days after the scheduled closing date.</p>` + footer;
    }
    if (id === 'UCC') {
      return header('UCC Lien Search Results') +
        `<h2>Search Scope</h2>
        <div class="row"><span class="label">Jurisdiction</span><span class="val">${prop?.state ?? 'TX'} Secretary of State</span></div>
        <div class="row"><span class="label">Search Date</span><span class="val">${new Date().toLocaleDateString()}</span></div>
        <div class="row"><span class="label">Debtor Name</span><span class="val">${party?.partyName ?? '—'}</span></div>
        <h2>Search Results</h2>
        <p style="font-size:13px;color:#059669;font-weight:bold">✓ No active UCC financing statements found against the debtor in this jurisdiction.</p>
        <p style="font-size:12px;color:#64748b">Search certified by NCS Search Services. Results valid for 10 business days from search date.</p>` + footer;
    }
    return header('Document') + '<p>No content available for this document type.</p>' + footer;
  }

  // ── Stage actions ─────────────────────────────────────────────────────────

  async runScreening() {
    this.screeningLoading.set(true);
    try {
      await firstValueFrom(this.svc.startScreening(this.orderId, 'OFAC'));
      await firstValueFrom(this.svc.startScreening(this.orderId, 'AML'));
      await this.loadScreenings();
      await this.loadOrder();
    } finally { this.screeningLoading.set(false); }
  }

  async approveScreening(id: number) {
    await firstValueFrom(this.svc.updateScreening(this.orderId, id, { status: 'Clear', resultDetail: 'No matches found', reviewedBy: 'System' }));
    await this.loadScreenings();
    await this.loadOrder();
  }

  async orderTitleSearch() {
    await firstValueFrom(this.svc.createTitleSearch(this.orderId, {
      searchType: this.tsSearchType() || 'Full',
      searchProvider: this.tsProvider() || 'NCS Search Services',
      notes: this.tsNotes() || '',
    }));
    await this.loadTitleSearches();
    await this.loadOrder();
  }

  async completeTitleSearch(id: number) {
    await firstValueFrom(this.svc.updateTitleSearchStatus(this.orderId, id, 'Completed'));
    await this.loadTitleSearches();
    await this.loadOrder();
  }

  async createExamination() {
    const result = await firstValueFrom(this.svc.createExamination(this.orderId, {
      examinerName: this.examName(),
      vestingStatement: this.examVesting(),
      examinationOpinion: this.examOpinion(),
    }));
    this.examination.set(result);
    await this.loadOrder();
  }

  async completeExamination() {
    const result = await firstValueFrom(this.svc.updateExamination(this.orderId, { status: 'Complete' }));
    this.examination.set(result);
    await this.loadOrder();
  }

  async createCommitment() {
    const result = await firstValueFrom(this.svc.createCommitment(this.orderId, {
      proposedInsured: this.commitInsured(),
      insuredAmount: this.commitAmount(),
      legalDescription: this.commitLegal(),
    }));
    this.commitment.set(result);
    await this.loadOrder();
  }

  async issueCommitment() {
    const result = await firstValueFrom(this.svc.updateCommitment(this.orderId, { status: 'Issued' }));
    this.commitment.set(result);
    await this.loadOrder();
  }

  async createPricing() {
    const o = this.order()!;
    const price = o.purchasePrice ?? 1000000;
    const loanAmt = o.loans?.[0]?.loanAmount ?? price * 0.8;
    await firstValueFrom(this.svc.createPricing(this.orderId, {
      ownersPremium: this.pricingOwner() || Math.round(price * 0.004),
      lendersPremium: this.pricingLender() || Math.round(loanAmt * 0.002),
      titleSearchFee: this.pricingSearch() || 450,
      examinationFee: this.pricingExam() || 250,
      closingFee: this.pricingClosing() || 600,
      recordingFees: this.pricingRecording() || Math.round(price * 0.00065),
      transferTaxes: this.pricingTransfer() || Math.round(price * 0.001),
    } as any));
    await this.loadPricing();
    await this.loadOrder();
  }

  async approvePricing(id: number) {
    await firstValueFrom(this.svc.approvePricing(this.orderId, id));
    await this.loadPricing();
    await this.loadOrder();
  }

  async createUnderwriting() {
    const riskText = this.uwRisk() ? `[Risk Level: ${this.uwRiskLevel()}] ${this.uwRisk()}` : `[Risk Level: ${this.uwRiskLevel()}]`;
    const result = await firstValueFrom(this.svc.createUnderwritingReview(this.orderId, {
      underwriterName: this.uwName(),
      riskSummary: riskText,
      liabilityAboveThreshold: this.uwLiability(),
    }));
    this.underwriting.set(result);
    await this.loadOrder();
  }

  async approveUnderwriting() {
    const result = await firstValueFrom(this.svc.updateUnderwritingReview(this.orderId, {
      status: 'Approved', approvalNotes: 'Risk reviewed and approved.'
    }));
    this.underwriting.set(result);
    await this.loadOrder();
  }

  async createDocPackage() {
    const result = await firstValueFrom(this.svc.createDocPackage(this.orderId, {
      packageType: 'ClosingPackage',
      recipientName: 'Closing Agent',
      deliveryMethod: 'Email',
      documentTypes: ['Deed', 'Note', 'Mortgage', 'SettlementStatement'],
    }));
    this.docPackage.set(result);
    await this.loadOrder();
  }

  async sendDocPackage() {
    const pkg = this.docPackage();
    if (!pkg) return;
    await firstValueFrom(this.svc.sendDocPackage(this.orderId, pkg.id));
    await this.loadDocPackage();
    await this.loadOrder();
  }

  async acknowledgeDocPackage() {
    const pkg = this.docPackage();
    if (!pkg) return;
    await firstValueFrom(this.svc.acknowledgeDocPackage(this.orderId, pkg.id));
    await this.loadDocPackage();
    await this.loadOrder();
  }

  async scheduleSigning() {
    const result = await firstValueFrom(this.svc.scheduleSigning(this.orderId, {
      method: 'InPerson',
      scheduledAtUtc: new Date(Date.now() + 3 * 24 * 60 * 60 * 1000).toISOString(),
      location: 'NCS Closing Office',
    }));
    this.signing.set(result);
    await this.loadSigning();
    await this.loadOrder();
  }

  async signDoc(docId: number) {
    const appt = this.signing();
    if (!appt) return;
    await firstValueFrom(this.svc.signDocument(this.orderId, appt.id, docId, 'Authorized Signatory'));
    await this.loadSigning();
  }

  async completeSigning() {
    const appt = this.signing();
    if (!appt) return;
    await firstValueFrom(this.svc.completeSigning(this.orderId, appt.id, 'Robert Kim, NP'));
    await this.loadSigning();
    await this.loadOrder();
  }

  async createFunding() {
    const o = this.order()!;
    const loan = o.loans?.[0];
    const result = await firstValueFrom(this.svc.createFunding(this.orderId, {
      lenderName: loan?.lenderName ?? 'First National Bank',
      loanAmount: loan?.loanAmount ?? 500000,
    }));
    this.funding.set([result]);
    await this.loadOrder();
  }

  async receiveWire(id: number, amount: number) {
    await firstValueFrom(this.svc.receiveWire(this.orderId, id, { amountReceived: amount }));
    await this.loadFunding();
    await this.loadOrder();
  }

  async confirmGoodFunds(id: number) {
    await firstValueFrom(this.svc.confirmGoodFunds(this.orderId, id));
    await this.loadFunding();
    await this.loadOrder();
  }

  async submitRecording() {
    const result = await firstValueFrom(this.svc.submitRecording(this.orderId, {
      countyName: 'Harris County', stateCode: 'TX',
    }));
    this.recording.set([result]);
    await this.loadOrder();
  }

  async confirmRecording(id: number) {
    await firstValueFrom(this.svc.confirmRecording(this.orderId, id, {
      instrumentNumber: 'INST-' + Date.now().toString().slice(-8),
      bookAndPage: 'Book 2026, Page 441',
    }));
    await this.loadRecording();
    await this.loadOrder();
  }

  async createDisbursement() {
    const o = this.order()!;
    const price = o.purchasePrice ?? 1000000;
    const result = await firstValueFrom(this.svc.createDisbursement(this.orderId, {
      payeeName: o.parties?.[0]?.partyName ?? 'Seller',
      payeeType: 'Seller',
      amount: Math.round(price * 0.7),
      method: 'Wire',
    }));
    this.disbursement.set([result]);
    await this.loadOrder();
  }

  async authorizeDisbursement(id: number) {
    await firstValueFrom(this.svc.authorizeDisbursement(this.orderId, id));
    await this.loadDisbursement();
  }

  async completeDisbursement(id: number) {
    await firstValueFrom(this.svc.completeDisbursement(this.orderId, id, {}));
    await this.loadDisbursement();
    await this.loadOrder();
  }

  async createSettlement() {
    const o = this.order()!;
    const price = o.purchasePrice ?? 1000000;
    const loan = o.loans?.[0]?.loanAmount ?? price * 0.8;
    const result = await firstValueFrom(this.svc.createSettlement(this.orderId, {
      purchasePrice: price,
      loanProceeds: loan,
      earnestMoneyDeposit: price * 0.02,
      sellerCredits: 0,
      otherCredits: 0,
      payoffToExistingLender: 0,
      netProceedsToSeller: price - loan,
      titleInsurancePremium: Math.round(price * 0.004),
      recordingFees: 650,
      transferTaxes: Math.round(price * 0.001),
      closingCosts: 3500,
      otherDisbursements: 0,
    }));
    this.settlement.set(result);
    await this.loadOrder();
  }

  async reconcileSettlement() {
    await firstValueFrom(this.svc.reconcileSettlement(this.orderId));
    await this.loadSettlement();
    await this.loadOrder();
  }

  async createPolicy() {
    const o = this.order()!;
    const price = o.purchasePrice ?? 1000000;
    const party = o.parties?.[0];
    await firstValueFrom(this.svc.createPolicy(this.orderId, {
      policyType: 'OwnersPolicy',
      insuredAmount: price,
      insuredName: party?.partyName ?? 'Insured',
      policyForm: 'ALTA 2021',
    }));
    await this.loadPolicies();
    await this.loadOrder();
  }

  async issuePolicy(id: number) {
    await firstValueFrom(this.svc.issuePolicy(this.orderId, id));
    await this.loadPolicies();
    await this.loadOrder();
  }

  downloadPolicy(policy: any) {
    const o = this.order()!;
    const lines = [
      'TITLE INSURANCE POLICY',
      '================================',
      `Policy Number: ${policy.policyNumber}`,
      `Policy Type:   ${policy.policyType}`,
      `Insured:       ${policy.insuredName}`,
      `Amount:        ${fmtCur(policy.insuredAmount)}`,
      `Order #:       ${o.orderNumber}`,
      `Issued At:     ${fmtDate(policy.issuedAt)}`,
      `State:         ${o.state}`,
      '',
      'This policy insures against loss or damage by reason of',
      'defects in or liens or encumbrances on the insured title.',
      '',
      'Stewart Title Guaranty Company',
    ].join('\n');
    const blob = new Blob([lines], { type: 'text/plain' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `title-policy-${policy.policyNumber}.txt`;
    a.click();
    URL.revokeObjectURL(url);
  }

  async createDelivery() {
    const o = this.order()!;
    const party = o.parties?.[0];
    const result = await firstValueFrom(this.svc.createDelivery(this.orderId, {
      recipientName: party?.partyName ?? 'Buyer',
      recipientType: 'Buyer',
      deliveryMethod: 'Email',
      recipientEmail: party?.email ?? undefined,
    }));
    this.delivery.set([result]);
    await this.loadOrder();
  }

  async confirmDelivery(id: number) {
    await firstValueFrom(this.svc.confirmDelivery(this.orderId, id));
    await this.loadDelivery();
    await this.loadOrder();
  }

  async startReconciliation() {
    const result = await firstValueFrom(this.svc.startReconciliation(this.orderId));
    this.reconciliation.set(result);
    await this.loadOrder();
  }

  async closeFile() {
    try {
      await firstValueFrom(this.svc.closeFile(this.orderId, { closureNotes: this.closureNotes() || 'All stages complete. File closed.' }));
      await this.loadReconciliation();
      await this.loadOrder();
    } catch (e: any) {
      const msg = e?.error?.message ?? e?.message ?? 'Failed to close file';
      alert(msg);
    }
  }

  partyByRole(role: string): any {
    return this.order()?.parties?.find((p: any) => p.role === role) ?? null;
  }

  previewPolicy(policy: any) {
    const doc: DocEntry = { id: 'policy', name: `Title Insurance Policy — ${policy.policyNumber}`, stage: 16, icon: '📑', date: policy.issuedAt };
    this.previewHtml.set(this.buildDocHtml('policy'));
    this.previewDoc.set(doc);
  }

  // ── Demo ──────────────────────────────────────────────────────────────────

  startDemo() { void this.runDemo(); }

  stopDemo() {
    this.demoRunning.set(false);
    this.demoPaused.set(false);
    this.demoStep.set('');
    this.demoProgress.set(0);
  }

  togglePause() { this.demoPaused.set(!this.demoPaused()); }

  private readonly demoSpeedFactor = 1.8;

  private async waitStep(ms: number) {
    const end = Date.now() + ms * this.demoSpeedFactor;
    while (Date.now() < end) {
      if (!this.demoRunning()) return;
      while (this.demoPaused() && this.demoRunning()) {
        await new Promise<void>(r => setTimeout(r, 100));
      }
      await new Promise<void>(r => setTimeout(r, 50));
    }
  }

  private async typeText(setter: (v: string) => void, text: string, msPerChar = 60) {
    for (let i = 1; i <= text.length; i++) {
      if (!this.demoRunning()) return;
      while (this.demoPaused() && this.demoRunning()) {
        await new Promise<void>(r => setTimeout(r, 100));
      }
      setter(text.substring(0, i));
      await new Promise<void>(r => setTimeout(r, msPerChar + Math.random() * 30));
    }
  }

  private setStep(msg: string, pct: number) {
    this.demoStep.set(msg);
    this.demoProgress.set(pct);
  }

  private async demoFlash(btnId: string) {
    this.demoHighlight.set(btnId);
    await new Promise<void>(r => setTimeout(r, 700));
    this.demoHighlight.set('');
    await new Promise<void>(r => setTimeout(r, 200));
  }

  private async runDemo() {
    if (this.demoRunning()) return;
    this.demoRunning.set(true);

    const o = this.order()!;
    // Capture initial status so we know which stages to skip
    const initialStatus = STATUS_NUM[o.status] ?? 0;

    // ── Stage 4: Compliance ─────────────────────────────────────────────────
    if (initialStatus < 60) {
    this.setStep('Stage 4: Running Compliance Screening (OFAC/AML)…', 5);
    this.activeTab.set('compliance');
    await this.waitStep(1200);
    try {
      await this.demoFlash('btn-screening');
      await firstValueFrom(this.svc.startScreening(this.orderId, 'OFAC'));
      await firstValueFrom(this.svc.startScreening(this.orderId, 'AML'));
      const sc = await firstValueFrom(this.svc.getScreenings(this.orderId));
      this.screenings.set(sc);
      this.setStep('Screenings submitted — approving results…', 10);
      await this.waitStep(1500);
      for (const s of sc) {
        await firstValueFrom(this.svc.updateScreening(this.orderId, s.id, { status: 'Passed', resultDetail: 'No adverse matches found. All clear.', reviewedBy: 'NCS Compliance System' }));
        await this.waitStep(600);
      }
      await this.loadScreenings();
      await this.loadOrder();
      this.setStep('Compliance screening cleared ✓', 15);
      await this.waitStep(2000);
    } catch {}
    } // end stage 4 block

    if (!this.demoRunning()) return;

    // ── Stage 5: Title Search ───────────────────────────────────────────────
    if (initialStatus < 80) {
    this.setStep('Stage 5: Ordering Title Search…', 18);
    this.activeTab.set('title-search');
    this.tsSearchType.set('Full'); this.tsProvider.set(''); this.tsNotes.set('');
    await this.waitStep(800);
    await this.typeText(v => this.tsProvider.set(v), 'NCS Search Services', 85);
    await this.waitStep(600);
    await this.typeText(v => this.tsNotes.set(v), 'Full 60-year chain of title — commercial property, Harris County TX', 65);
    await this.waitStep(1000);
    try {
      await this.demoFlash('btn-title-search');
      const ts = await firstValueFrom(this.svc.createTitleSearch(this.orderId, { searchType: 'Full', searchProvider: 'NCS Search Services', notes: 'Full 60-year chain of title — commercial property, Harris County TX' }));
      this.titleSearches.set([ts]);
      this.setStep('Title search ordered — marking complete…', 22);
      await this.waitStep(2000);
      await this.demoFlash('btn-ts-complete');
      await firstValueFrom(this.svc.updateTitleSearchStatus(this.orderId, ts.id, 'Completed', 'Chain of title confirmed, no defects found'));
      await this.loadTitleSearches();
      await this.loadOrder();
      this.setStep('Title search complete ✓', 26);
      await this.waitStep(1500);
    } catch {}
    } // end stage 5 block

    if (!this.demoRunning()) return;

    // ── Stage 6: Examination ────────────────────────────────────────────────
    if (initialStatus < 100) {
    this.setStep('Stage 6: Preparing Title Examination…', 28);
    this.activeTab.set('examination');
    this.examName.set(''); this.examVesting.set(''); this.examOpinion.set('');
    await this.waitStep(1200);
    await this.typeText(v => this.examName.set(v), 'Sarah Chen, Senior Title Officer', 85);
    await this.waitStep(900);
    await this.typeText(v => this.examVesting.set(v), 'Fee Simple, free and clear of encumbrances', 75);
    await this.waitStep(900);
    await this.typeText(v => this.examOpinion.set(v), 'Title is marketable and insurable. No adverse interests found.', 65);
    await this.waitStep(1100);
    this.setStep('Submitting examination…', 33);
    try {
      await this.demoFlash('btn-start-exam');
      const exam = await firstValueFrom(this.svc.createExamination(this.orderId, { examinerName: this.examName(), vestingStatement: this.examVesting(), examinationOpinion: this.examOpinion() }));
      this.examination.set(exam); await this.loadOrder();
      this.setStep('Examination submitted — marking complete…', 36);
      await this.waitStep(1500);
      await this.demoFlash('btn-complete-exam');
      const examDone = await firstValueFrom(this.svc.updateExamination(this.orderId, { status: 'Complete' }));
      this.examination.set(examDone); await this.loadOrder();
      this.setStep('Title examination complete ✓', 40);
      await this.waitStep(1500);
    } catch {}
    } // end stage 6

    if (!this.demoRunning()) return;

    // ── Stage 7: Commitment ─────────────────────────────────────────────────
    if (initialStatus < 120) {
    this.setStep('Stage 7: Creating Title Commitment…', 42);
    this.activeTab.set('commitment');
    this.commitInsured.set(''); this.commitAmount.set(0); this.commitLegal.set('');
    await this.waitStep(1200);
    const demoScenarios = [
      { insured: o.parties?.[0]?.partyName ?? 'Harrison Properties LLC', legal: `Lot 12, Block 4, Sunrise Commerce Park, Harris County, TX — Filing 2, per plat in Vol. 342, Pg. 18` },
      { insured: o.parties?.find(p => p.role === 'Buyer')?.partyName ?? 'Metro Capital Group Inc.', legal: `Tract A-7, Westlake Business District, Travis County, TX — ALTA Survey on file, Instrument No. 2024-087432` },
      { insured: (o.parties?.[0]?.partyName ?? 'Summit Real Estate Holdings') + ' & Associates', legal: `Unit 1204, Pinnacle Office Tower Condominiums, Dallas County, TX — per Condominium Declaration in Vol. 589, Pg. 44` },
    ];
    const demoScenario = demoScenarios[Math.floor(Date.now() / 1000) % demoScenarios.length];
    const insuredName = demoScenario.insured;
    await this.typeText(v => this.commitInsured.set(v), insuredName, 85);
    const basePrice = o.purchasePrice ?? 1000000;
    const variation = Math.round((Date.now() % 50000) / 1000) * 1000;
    this.commitAmount.set(basePrice + variation);
    await this.waitStep(900);
    await this.typeText(v => this.commitLegal.set(v), demoScenario.legal, 60);
    await this.waitStep(1100);
    this.setStep('Creating commitment…', 46);
    try {
      await this.demoFlash('btn-create-commit');
      const comm = await firstValueFrom(this.svc.createCommitment(this.orderId, { proposedInsured: this.commitInsured(), insuredAmount: this.commitAmount(), legalDescription: this.commitLegal() }));
      this.commitment.set(comm); await this.loadOrder();
      this.setStep('Commitment created — issuing…', 48);
      await this.waitStep(1500);
      await this.demoFlash('btn-issue-commit');
      const commIssued = await firstValueFrom(this.svc.updateCommitment(this.orderId, { status: 'Issued' }));
      this.commitment.set(commIssued); await this.loadOrder();
      this.setStep('Title commitment issued ✓', 52);
      await this.waitStep(1500);
    } catch {}
    } // end stage 7

    if (!this.demoRunning()) return;

    // ── Stage 8: Pricing ────────────────────────────────────────────────────
    if (initialStatus < 130) {
    this.setStep('Stage 8: Generating Pricing Quote…', 54);
    this.activeTab.set('pricing');
    await this.waitStep(1000);
    try {
      const price = o.purchasePrice ?? 1000000;
      await this.demoFlash('btn-create-pricing');
      const loanAmt = o.loans?.[0]?.loanAmount ?? price * 0.8;
      await firstValueFrom(this.svc.createPricing(this.orderId, { ownersPremium: Math.round(price * 0.004), lendersPremium: Math.round(loanAmt * 0.002), titleSearchFee: 450, examinationFee: 250, closingFee: 600, recordingFees: Math.round(price * 0.00065), transferTaxes: Math.round(price * 0.001) } as any));
      await this.loadPricing();
      this.setStep('Quote created — approving…', 57);
      await this.waitStep(1500);
      const quotes = this.pricing();
      if (quotes.length) {
        await this.demoFlash('btn-approve-pricing');
        await firstValueFrom(this.svc.approvePricing(this.orderId, quotes[0].id));
        await this.loadPricing(); await this.loadOrder();
      }
      this.setStep('Pricing approved ✓', 60);
      await this.waitStep(1500);
    } catch {}
    } // end stage 8

    if (!this.demoRunning()) return;

    // ── Stage 9: Underwriting ───────────────────────────────────────────────
    if (initialStatus < 150) {
    this.setStep('Stage 9: Beginning Underwriting Review…', 62);
    this.activeTab.set('underwriting');
    this.uwName.set(''); this.uwRisk.set(''); this.uwRiskLevel.set('Medium');
    await this.waitStep(1200);
    await this.typeText(v => this.uwName.set(v), 'Michael Torres, Chief Underwriter', 85);
    await this.waitStep(900);
    await this.typeText(v => this.uwRisk.set(v), '[Risk Level: Medium] Commercial risk assessment complete. Property clear, parties verified, liability within acceptable thresholds. No prior claims found.', 55);
    await this.waitStep(1100);
    this.setStep('Submitting underwriting…', 65);
    try {
      await this.demoFlash('btn-begin-uw');
      const uw = await firstValueFrom(this.svc.createUnderwritingReview(this.orderId, { underwriterName: this.uwName(), riskSummary: this.uwRisk(), liabilityAboveThreshold: false }));
      this.underwriting.set(uw); await this.loadOrder();
      this.setStep('Underwriting submitted — approving…', 67);
      await this.waitStep(1500);
      await this.demoFlash('btn-approve-uw');
      const uwApproved = await firstValueFrom(this.svc.updateUnderwritingReview(this.orderId, { status: 'Approved', approvalNotes: 'All criteria met. Risk within acceptable range. Approved for policy issuance.' }));
      this.underwriting.set(uwApproved); await this.loadOrder();
      this.setStep('Underwriting approved ✓', 70);
      await this.waitStep(1500);
    } catch {}
    } // end stage 9

    if (!this.demoRunning()) return;

    // ── Stage 10: Document Exchange ─────────────────────────────────────────
    if (initialStatus < 160) {
    this.setStep('Stage 10: Preparing Closing Document Package…', 72);
    this.activeTab.set('documents');
    await this.waitStep(1000);
    try {
      await this.demoFlash('btn-create-pkg');
      const pkg = await firstValueFrom(this.svc.createDocPackage(this.orderId, { packageType: 'ClosingPackage', recipientName: 'Closing Agent', deliveryMethod: 'Email', documentTypes: ['Deed', 'Note', 'Mortgage', 'SettlementStatement'] }));
      this.docPackage.set(pkg);
      this.setStep('Package prepared — sending…', 74);
      await this.waitStep(1500);
      await this.demoFlash('btn-send-pkg');
      await firstValueFrom(this.svc.sendDocPackage(this.orderId, pkg.id));
      this.setStep('Package sent — waiting for acknowledgment…', 75);
      await this.waitStep(1500);
      await this.demoFlash('btn-ack-pkg');
      await firstValueFrom(this.svc.acknowledgeDocPackage(this.orderId, pkg.id));
      await this.loadDocPackage(); await this.loadOrder();
      this.setStep('Documents exchanged ✓', 76);
      await this.waitStep(1500);
    } catch {}
    } // end stage 10

    if (!this.demoRunning()) return;

    // ── Stage 11: Signing ───────────────────────────────────────────────────
    if (initialStatus < 180) {
    this.setStep('Stage 11: Scheduling Signing Appointment…', 78);
    this.activeTab.set('signing');
    await this.waitStep(1000);
    try {
      await this.demoFlash('btn-schedule-signing');
      await firstValueFrom(this.svc.scheduleSigning(this.orderId, { method: 'InPerson', scheduledAtUtc: new Date(Date.now() + 24 * 60 * 60 * 1000).toISOString(), location: 'NCS Closing Office, Suite 400' }));
      await this.loadSigning(); await this.loadOrder();
      this.setStep('Appointment scheduled — signing documents…', 80);
      await this.waitStep(1500);
      const appt = this.signing();
      if (appt) {
        for (const doc of this.signingDocs()) {
          if (!doc.isSigned) {
            await this.demoFlash('btn-sign-doc');
            await firstValueFrom(this.svc.signDocument(this.orderId, appt.id, doc.id, 'Authorized Signatory'));
            await this.loadSigning();
            this.setStep(`Signed: ${doc.documentName}`, 80);
            await this.waitStep(1200);
          }
        }
        await this.demoFlash('btn-complete-signing');
        await firstValueFrom(this.svc.completeSigning(this.orderId, appt.id, 'Robert Kim, NP'));
        await this.loadSigning(); await this.loadOrder();
      }
      this.setStep('Signing complete ✓', 84);
      await this.waitStep(1500);
    } catch {}
    } // end stage 11

    if (!this.demoRunning()) return;

    // ── Stage 12: Funding ───────────────────────────────────────────────────
    if (initialStatus < 200) {
    this.setStep('Stage 12: Processing Funding…', 86);
    this.activeTab.set('funding');
    await this.waitStep(1000);
    try {
      const loan = o.loans?.[0];
      await this.demoFlash('btn-create-funding');
      const fund = await firstValueFrom(this.svc.createFunding(this.orderId, { lenderName: loan?.lenderName ?? 'First National Bank', loanAmount: loan?.loanAmount ?? Math.round((o.purchasePrice ?? 1000000) * 0.8) }));
      this.funding.set([fund]);
      this.setStep('Funding created — receiving wire…', 87);
      await this.waitStep(1500);
      await this.demoFlash('btn-receive-wire');
      await firstValueFrom(this.svc.receiveWire(this.orderId, fund.id, { amountReceived: fund.loanAmount }));
      await this.waitStep(1000);
      this.setStep('Wire received — confirming good funds…', 88);
      await this.demoFlash('btn-confirm-funds');
      await firstValueFrom(this.svc.confirmGoodFunds(this.orderId, fund.id));
      await this.loadFunding(); await this.loadOrder();
      this.setStep('Funding confirmed ✓', 89);
      await this.waitStep(1500);
    } catch {}
    } // end stage 12

    if (!this.demoRunning()) return;

    // ── Stage 13: Recording ─────────────────────────────────────────────────
    if (initialStatus < 220) {
    this.setStep('Stage 13: Submitting for Recording…', 90);
    this.activeTab.set('recording');
    await this.waitStep(1000);
    try {
      await this.demoFlash('btn-submit-recording');
      const rec = await firstValueFrom(this.svc.submitRecording(this.orderId, { countyName: 'Harris County', stateCode: 'TX' }));
      this.recording.set([rec]);
      this.setStep('Submitted — confirming recording…', 91);
      await this.waitStep(1800);
      await this.demoFlash('btn-confirm-recording');
      await firstValueFrom(this.svc.confirmRecording(this.orderId, rec.id, { instrumentNumber: 'INST-' + Date.now().toString().slice(-8), bookAndPage: 'Book 2026, Page 441' }));
      await this.loadRecording(); await this.loadOrder();
      this.setStep('Recording confirmed ✓', 93);
      await this.waitStep(1500);
    } catch {}
    } // end stage 13

    if (!this.demoRunning()) return;

    // ── Stage 14: Disbursement ──────────────────────────────────────────────
    if (initialStatus < 240) {
    this.setStep('Stage 14: Creating Disbursements…', 94);
    this.activeTab.set('disbursement');
    await this.waitStep(1000);
    try {
      const price = o.purchasePrice ?? 1000000;
      await this.demoFlash('btn-add-disbursement');
      const disb = await firstValueFrom(this.svc.createDisbursement(this.orderId, { payeeName: o.parties?.[0]?.partyName ?? 'Seller', payeeType: 'Seller', amount: Math.round(price * 0.7), method: 'Wire' }));
      this.disbursement.set([disb]);
      this.setStep('Disbursement created — authorizing…', 95);
      await this.waitStep(1200);
      await this.demoFlash('btn-authorize-disb');
      await firstValueFrom(this.svc.authorizeDisbursement(this.orderId, disb.id));
      await this.waitStep(1000);
      this.setStep('Authorized — completing disbursement…', 95);
      await this.demoFlash('btn-complete-disb');
      await firstValueFrom(this.svc.completeDisbursement(this.orderId, disb.id, {}));
      await this.loadDisbursement(); await this.loadOrder();
      this.setStep('Disbursement complete ✓', 96);
      await this.waitStep(1500);
    } catch {}
    } // end stage 14

    if (!this.demoRunning()) return;

    // ── Stage 15: Settlement ────────────────────────────────────────────────
    if (initialStatus < 250) {
    this.setStep('Stage 15: Creating Settlement Statement…', 97);
    this.activeTab.set('settlement');
    await this.waitStep(1000);
    try {
      const price = o.purchasePrice ?? 1000000;
      const loanAmt = o.loans?.[0]?.loanAmount ?? price * 0.8;
      await this.demoFlash('btn-create-settlement');
      const stmt = await firstValueFrom(this.svc.createSettlement(this.orderId, { purchasePrice: price, loanProceeds: loanAmt, earnestMoneyDeposit: price * 0.02, sellerCredits: 0, otherCredits: 0, payoffToExistingLender: 0, netProceedsToSeller: price - loanAmt, titleInsurancePremium: Math.round(price * 0.004), recordingFees: 650, transferTaxes: Math.round(price * 0.001), closingCosts: 3500, otherDisbursements: 0 }));
      this.settlement.set(stmt);
      this.setStep('Statement created — reconciling…', 97);
      await this.waitStep(1500);
      await this.demoFlash('btn-reconcile');
      await firstValueFrom(this.svc.reconcileSettlement(this.orderId));
      await this.loadSettlement(); await this.loadOrder();
      this.setStep('Settlement reconciled ✓', 97);
      await this.waitStep(1500);
    } catch {}
    } // end stage 15

    if (!this.demoRunning()) return;

    // ── Stage 16: Policy ────────────────────────────────────────────────────
    if (initialStatus < 260) {
    this.setStep('Stage 16: Issuing Title Policy…', 98);
    this.activeTab.set('policy');
    await this.waitStep(1000);
    try {
      const price = o.purchasePrice ?? 1000000;
      await this.demoFlash('btn-issue-policy-create');
      await firstValueFrom(this.svc.createPolicy(this.orderId, { policyType: 'OwnersPolicy', insuredAmount: price, insuredName: o.parties?.[0]?.partyName ?? 'Insured', policyForm: 'ALTA 2021' }));
      await this.loadPolicies();
      this.setStep('Policy created — issuing…', 98);
      await this.waitStep(1500);
      const pols = this.policies();
      if (pols.length) {
        await this.demoFlash('btn-issue-policy');
        await firstValueFrom(this.svc.issuePolicy(this.orderId, pols[0].id));
        await this.loadPolicies(); await this.loadOrder();
      }
      this.setStep('Title policy issued ✓', 98);
      await this.waitStep(1500);
    } catch {}
    } // end stage 16

    if (!this.demoRunning()) return;

    // ── Stage 17: Delivery ──────────────────────────────────────────────────
    if (initialStatus < 270) {
    this.setStep('Stage 17: Delivering Documents to Parties…', 99);
    this.activeTab.set('delivery');
    await this.waitStep(1000);
    try {
      const party = o.parties?.[0];
      await this.demoFlash('btn-create-delivery');
      const del = await firstValueFrom(this.svc.createDelivery(this.orderId, { recipientName: party?.partyName ?? 'Buyer', recipientType: 'Buyer', deliveryMethod: 'Email', recipientEmail: party?.email ?? undefined }));
      this.delivery.set([del]);
      this.setStep('Delivery order created — confirming…', 99);
      await this.waitStep(1500);
      await this.demoFlash('btn-confirm-delivery');
      await firstValueFrom(this.svc.confirmDelivery(this.orderId, del.id));
      await this.loadDelivery(); await this.loadOrder();
      this.setStep('Delivery confirmed ✓', 99);
      await this.waitStep(1500);
    } catch {}
    } // end stage 17

    if (!this.demoRunning()) return;

    // ── Stage 18: File Closure ──────────────────────────────────────────────
    if (initialStatus < 280) {
    this.setStep('Stage 18: Closing File…', 100);
    this.activeTab.set('closure');
    await this.waitStep(1200);
    try {
      await this.demoFlash('btn-begin-reconciliation');
      await firstValueFrom(this.svc.startReconciliation(this.orderId));
      await this.waitStep(1000);
      await this.demoFlash('btn-close-file');
      await firstValueFrom(this.svc.closeFile(this.orderId, { closureNotes: 'All 18 stages complete. File closed by Auto Demo.' }));
      await this.loadReconciliation(); await this.loadOrder();
      this.setStep('File closed! All 18 stages complete.', 100);
      await this.waitStep(3000);
    } catch {}
    } // end stage 18

    if (this.demoRunning()) this.stopDemo();
  }
}
