import { Component, signal, inject, OnInit, computed } from '@angular/core';
import { RouterLink, Router } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { DecimalPipe, DatePipe } from '@angular/common';
import { firstValueFrom } from 'rxjs';
import { OrderService } from '../../services/order.service';
import { AuthService } from '../../core/auth.service';
import { OrderSummary } from '../../models/order.model';

const STAGE_LABELS: Record<string, string> = {
  Draft: 'Draft', Opened: 'Opened', PartiesAdded: 'Parties Added',
  PropertyAdded: 'Property Added', ReadyForTitleSearch: 'Ready',
  ScreeningInProgress: 'Screening', ScreeningComplete: 'Screened',
  TitleSearchOrdered: 'Search Ordered', TitleSearchComplete: 'Search Done',
  ExaminationInProgress: 'Examination', ExaminationComplete: 'Examined',
  CommitmentDraft: 'Commitment Draft', CommitmentIssued: 'Commitment Issued',
  PricingDraft: 'Pricing', PricingApproved: 'Priced',
  UnderwritingInProgress: 'Underwriting', UnderwritingApproved: 'UW Approved',
  DocumentsExchanged: 'Docs Exchanged',
  SigningScheduled: 'Signing Sched.', SigningComplete: 'Signed',
  FundingPending: 'Funding', FundingConfirmed: 'Funded',
  RecordingSubmitted: 'Recording', RecordingConfirmed: 'Recorded',
  DisbursementInProgress: 'Disbursement', DisbursementComplete: 'Disbursed',
  SettlementReconciled: 'Settled',
  PolicyIssued: 'Policy Issued',
  DocumentsDelivered: 'Delivered',
  FileClosed: 'Closed', FileArchived: 'Archived',
  Cancelled: 'Cancelled', OnHold: 'On Hold',
};

function statusClass(s: string): string {
  if (!s) return 'badge-draft';
  if (s === 'Cancelled') return 'badge-cancelled';
  if (s === 'FileClosed' || s === 'FileArchived') return 'badge-closed';
  if (['PolicyIssued','DocumentsDelivered'].includes(s)) return 'badge-issued';
  if (['UnderwritingApproved','PricingApproved','SigningComplete','FundingConfirmed','RecordingConfirmed','DisbursementComplete','SettlementReconciled'].includes(s)) return 'badge-approved';
  if (s === 'Draft') return 'badge-draft';
  return 'badge-inprogress';
}

@Component({
  selector: 'app-dashboard',
  imports: [RouterLink, FormsModule, DecimalPipe, DatePipe],
  template: `
    <div style="padding:24px">
      <!-- Header -->
      <div class="page-header">
        <div>
          <div class="page-title">Dashboard</div>
          <div class="page-sub">National Commercial Services · Title Production</div>
        </div>
        <div style="display:flex;gap:10px;align-items:center">
          <button class="btn btn-demo" [class.running]="demoRunning()" (click)="toggleDemo()">
            {{ demoRunning() ? '■ Stop Demo' : '▶ Auto Demo' }}
          </button>
          <a routerLink="/orders/new" class="btn btn-primary">+ New Order</a>
        </div>
      </div>

      <!-- Stat cards -->
      <div style="display:grid;grid-template-columns:repeat(5,1fr);gap:14px;margin-bottom:22px">
        <div class="stat-card">
          <div class="stat-label">Total Orders</div>
          <div class="stat-value">{{ stats().total }}</div>
          <div class="stat-sub">All time</div>
        </div>
        <div class="stat-card">
          <div class="stat-label">Open / Active</div>
          <div class="stat-value" style="color:var(--primary)">{{ stats().open }}</div>
          <div class="stat-sub">In pipeline</div>
        </div>
        <div class="stat-card">
          <div class="stat-label">In Progress</div>
          <div class="stat-value" style="color:#d97706">{{ stats().inProgress }}</div>
          <div class="stat-sub">Needs action</div>
        </div>
        <div class="stat-card">
          <div class="stat-label">Closed</div>
          <div class="stat-value" style="color:var(--success)">{{ stats().closed }}</div>
          <div class="stat-sub">This quarter</div>
        </div>
        <div class="stat-card">
          <div class="stat-label">Cancelled</div>
          <div class="stat-value" style="color:var(--danger)">{{ stats().cancelled }}</div>
          <div class="stat-sub">Total</div>
        </div>
      </div>

      <!-- Orders table -->
      <div class="card" style="padding:0;overflow:hidden">
        <div style="padding:16px 20px;border-bottom:1px solid var(--border);display:flex;justify-content:space-between;align-items:center">
          <div class="section-title" style="margin:0">Recent Orders</div>
          <div style="display:flex;gap:10px">
            <input class="form-control" style="width:220px" [(ngModel)]="search" placeholder="Search orders…" (input)="applyFilter()" />
            <select class="form-control" style="width:170px" [(ngModel)]="filterStatus" (change)="applyFilter()">
              <option value="">All Statuses</option>
              @for (s of statusOptions; track s.value) {
                <option [value]="s.value">{{ s.label }}</option>
              }
            </select>
            <a routerLink="/orders" class="btn btn-secondary btn-sm">View All</a>
          </div>
        </div>

        @if (loading()) {
          <div class="loading-state"><div class="spinner"></div> Loading orders…</div>
        } @else if (filtered().length === 0) {
          <div class="empty-state">
            <div class="empty-icon">📋</div>
            <p>No orders found. <a routerLink="/orders/new">Create your first order</a>.</p>
          </div>
        } @else {
          <table class="data-table">
            <thead><tr>
              <th>Order #</th><th>Type</th><th>State</th><th>Property</th>
              <th>Purchase Price</th><th>Status</th><th>Created</th>
            </tr></thead>
            <tbody>
              @for (o of paginated(); track o.publicId) {
                <tr style="cursor:pointer" (click)="openOrder(o.publicId)">
                  <td><span class="order-num-cell">{{ o.orderNumber }}</span></td>
                  <td>{{ o.transactionType }}</td>
                  <td>{{ safeValue(o.state) }}</td>
                  <td style="max-width:200px;overflow:hidden;text-overflow:ellipsis;white-space:nowrap">
                    {{ propertyDisplay(o) }}
                  </td>
                  <td>{{ o.purchasePrice ? ('$' + (o.purchasePrice | number:'1.0-0')) : '—' }}</td>
                  <td><span class="badge {{ statusBadge(o.status) }}">{{ stageLabel(o.status) }}</span></td>
                  <td>{{ o.createdAtUtc | date:'MMM d, y' }}</td>
                </tr>
              }
            </tbody>
          </table>
          <div style="padding:12px 20px;border-top:1px solid var(--border);display:flex;justify-content:space-between;align-items:center">
            <span style="font-size:12px;color:var(--text-muted)">
              Showing {{ pageStart() + 1 }}–{{ pageEnd() }} of {{ filtered().length }}
            </span>
            <div class="pagination">
              <button class="page-btn" [disabled]="page() === 1" (click)="page.set(page() - 1)">‹</button>
              @for (p of pageNums(); track p) {
                <button class="page-btn" [class.active]="p === page()" (click)="page.set(p)">{{ p }}</button>
              }
              <button class="page-btn" [disabled]="page() === totalPages()" (click)="page.set(page() + 1)">›</button>
            </div>
          </div>
        }
      </div>

      <!-- Demo overlay -->
      @if (demoRunning()) {
        <div class="demo-overlay">
          <div class="demo-title">Auto Demo Running</div>
          <div class="demo-step">{{ demoStep() }}</div>
          <div class="demo-progress">
            <div class="demo-progress-bar" [style.width]="demoProgress() + '%'"></div>
          </div>
        </div>
      }
    </div>
  `
})
export class DashboardComponent implements OnInit {
  private svc = inject(OrderService);
  private auth = inject(AuthService);
  private router = inject(Router);

  orders = signal<OrderSummary[]>([]);
  loading = signal(true);
  search = '';
  filterStatus = '';
  page = signal(1);
  pageSize = 10;

  demoRunning = signal(false);
  demoStep = signal('Initializing…');
  demoProgress = signal(0);
  private demoTimers: ReturnType<typeof setTimeout>[] = [];

  statusOptions = [
    { value: 'Draft', label: 'Draft' },
    { value: 'ScreeningInProgress', label: 'Compliance' },
    { value: 'TitleSearchOrdered', label: 'Title Search' },
    { value: 'ExaminationComplete', label: 'Examination' },
    { value: 'CommitmentIssued', label: 'Commitment' },
    { value: 'UnderwritingApproved', label: 'UW Approved' },
    { value: 'PolicyIssued', label: 'Policy Issued' },
    { value: 'FileArchived', label: 'Closed' },
    { value: 'Cancelled', label: 'Cancelled' },
  ];

  filtered = computed(() => {
    let list = this.orders();
    if (this.search) {
      const q = this.search.toLowerCase();
      list = list.filter(o => o.orderNumber.toLowerCase().includes(q));
    }
    if (this.filterStatus) list = list.filter(o => o.status === this.filterStatus);
    return list;
  });

  stats = computed(() => {
    const all = this.orders();
    return {
      total: all.length,
      open: all.filter(o => o.status === 'Opened' || o.status === 'Draft').length,
      inProgress: all.filter(o => !['Draft','Opened','FileClosed','FileArchived','Cancelled'].includes(o.status)).length,
      closed: all.filter(o => o.status === 'FileClosed' || o.status === 'FileArchived').length,
      cancelled: all.filter(o => o.status === 'Cancelled').length,
    };
  });

  totalPages = computed(() => Math.max(1, Math.ceil(this.filtered().length / this.pageSize)));
  pageStart = computed(() => (this.page() - 1) * this.pageSize);
  pageEnd = computed(() => Math.min(this.pageStart() + this.pageSize, this.filtered().length));
  paginated = computed(() => this.filtered().slice(this.pageStart(), this.pageEnd()));
  pageNums = computed(() => {
    const total = this.totalPages();
    const cur = this.page();
    const pages: number[] = [];
    for (let i = Math.max(1, cur - 2); i <= Math.min(total, cur + 2); i++) pages.push(i);
    return pages;
  });

  ngOnInit() { this.loadOrders(); }

  loadOrders() {
    this.loading.set(true);
    this.svc.getOrders().subscribe({
      next: orders => { this.orders.set(orders); this.loading.set(false); },
      error: () => this.loading.set(false)
    });
  }

  applyFilter() { this.page.set(1); }

  stageLabel(s: string) { return STAGE_LABELS[s] ?? s; }
  statusBadge(s: string) { return statusClass(s); }
  openOrder(id: string) { void this.router.navigate(['/orders', id]); }

  safeValue(v?: string | null): string {
    if (!v || v === 'string' || v.toLowerCase() === 'string') return '—';
    return v;
  }

  propertyDisplay(o: any): string {
    const city = o.propertyCity && o.propertyCity !== 'string' ? o.propertyCity : null;
    const addr = o.propertyAddress && o.propertyAddress !== 'string' ? o.propertyAddress : null;
    const state = o.state && o.state !== 'string' ? o.state : null;
    if (addr && city) return `${addr}, ${city}`;
    if (addr) return addr;
    if (city && state) return `${city}, ${state}`;
    if (city) return city;
    return '—';
  }

  toggleDemo() {
    if (this.demoRunning()) {
      this.stopDemo();
    } else {
      this.startDemo();
    }
  }

  startDemo() { void this.startDemoAsync(); }

  async startDemoAsync() {
    if (this.demoRunning()) return;
    this.demoRunning.set(true);
    this.demoProgress.set(50);
    this.demoStep.set('Starting demo — opening order intake wizard…');
    await new Promise<void>(r => setTimeout(r, 800));
    this.stopDemo();
    this.router.navigate(['/orders', 'new'], { queryParams: { demo: 'true' } });
  }

  stopDemo() {
    this.demoTimers.forEach(t => clearTimeout(t));
    this.demoTimers = [];
    this.demoRunning.set(false);
    this.demoStep.set('');
    this.demoProgress.set(0);
  }
}
