import { Component, signal, inject, OnInit, computed } from '@angular/core';
import { RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { OrderService } from '../../services/order.service';
import { OrderSummary } from '../../models/order.model';

const STATUS_LABELS: Record<string, string> = {
  Draft:'Draft',Opened:'Opened',PartiesAdded:'Parties Added',PropertyAdded:'Property Added',
  ReadyForTitleSearch:'Ready',ScreeningInProgress:'Screening',ScreeningComplete:'Screened',
  TitleSearchOrdered:'Search Ordered',TitleSearchComplete:'Search Done',
  ExaminationInProgress:'Examination',ExaminationComplete:'Examined',
  CommitmentDraft:'Commitment Draft',CommitmentIssued:'Commitment Issued',
  UnderwritingInProgress:'Underwriting',UnderwritingApproved:'UW Approved',
  PricingDraft:'Pricing',PricingApproved:'Priced',
  DocExchangeInProgress:'Doc Exchange',DocExchangeComplete:'Docs Ready',
  SigningScheduled:'Signing Sched.',SigningComplete:'Signed',
  FundingInProgress:'Funding',FundingComplete:'Funded',
  RecordingOrdered:'Recording',RecordingConfirmed:'Recorded',
  DisbursementInProgress:'Disbursement',DisbursementComplete:'Disbursed',
  SettlementDraft:'Settlement',SettlementReconciled:'Settled',
  PolicyIssued:'Policy Issued',DeliveryComplete:'Delivered',
  FileArchived:'Closed',Cancelled:'Cancelled',
};

function badgeClass(s: string): string {
  if (s==='Cancelled') return 'badge-cancelled';
  if (s==='FileArchived') return 'badge-closed';
  if (['PolicyIssued','DeliveryComplete','UnderwritingApproved','PricingApproved','SigningComplete','FundingComplete','RecordingConfirmed','DisbursementComplete','SettlementReconciled'].includes(s)) return 'badge-approved';
  if (s==='Draft'||s==='Opened') return 'badge-draft';
  return 'badge-inprogress';
}

@Component({
  selector: 'app-orders-list',
  imports: [RouterLink, FormsModule],
  template: `
    <div style="padding:24px">
      <div class="page-header">
        <div>
          <div class="page-title">Orders</div>
          <div class="page-sub">{{ filtered().length }} order(s) found</div>
        </div>
        <a routerLink="/orders/new" class="btn btn-primary">+ New Order</a>
      </div>

      <div class="card" style="padding:0;overflow:hidden">
        <div style="padding:14px 20px;border-bottom:1px solid var(--border);display:flex;gap:10px;flex-wrap:wrap">
          <input class="form-control" style="flex:1;min-width:200px" [(ngModel)]="search" placeholder="Search by order # or property…" (input)="page.set(1)" />
          <select class="form-control" style="width:180px" [(ngModel)]="filterStatus" (change)="page.set(1)">
            <option value="">All Statuses</option>
            @for (s of statusOptions; track s) {
              <option [value]="s">{{ STATUS_LABELS[s] ?? s }}</option>
            }
          </select>
          <select class="form-control" style="width:140px" [(ngModel)]="filterType" (change)="page.set(1)">
            <option value="">All Types</option>
            <option value="Purchase">Purchase</option>
            <option value="Refinance">Refinance</option>
          </select>
          <button class="btn btn-secondary btn-sm" (click)="clearFilters()">Clear</button>
        </div>

        @if (loading()) {
          <div class="loading-state"><div class="spinner"></div> Loading orders…</div>
        } @else if (filtered().length === 0) {
          <div class="empty-state">
            <div class="empty-icon">🔍</div>
            <p>No orders match your filters.</p>
          </div>
        } @else {
          <table class="data-table">
            <thead><tr>
              <th>Order #</th><th>Type</th><th>State</th><th>Property</th>
              <th>Purchase Price</th><th>Primary Party</th><th>Status</th><th>Created</th><th></th>
            </tr></thead>
            <tbody>
              @for (o of paginated(); track o.publicId) {
                <tr>
                  <td><span class="order-num-cell">{{ o.orderNumber }}</span></td>
                  <td><span class="badge" [class]="o.transactionType==='Purchase'?'badge-open':'badge-pending'">{{ o.transactionType }}</span></td>
                  <td>{{ o.state }}</td>
                  <td style="max-width:200px;overflow:hidden;text-overflow:ellipsis;white-space:nowrap">{{ o.zipCode || o.state }}</td>
                  <td>{{ o.purchasePrice ? ('$' + o.purchasePrice.toLocaleString()) : '—' }}</td>
                  <td>—</td>
                  <td><span class="badge {{ badgeClass(o.status) }}">{{ STATUS_LABELS[o.status] ?? o.status }}</span></td>
                  <td style="color:var(--text-muted)">{{ formatDate(o.createdAtUtc) }}</td>
                  <td><a [routerLink]="['/orders', o.publicId]" class="btn btn-secondary btn-sm">Open →</a></td>
                </tr>
              }
            </tbody>
          </table>
          <div style="padding:12px 20px;border-top:1px solid var(--border);display:flex;justify-content:space-between;align-items:center">
            <span style="font-size:12px;color:var(--text-muted)">
              {{ pageStart() + 1 }}–{{ pageEnd() }} of {{ filtered().length }} orders
            </span>
            <div class="pagination">
              <button class="page-btn" [disabled]="page()===1" (click)="page.set(page()-1)">‹</button>
              @for (p of pageNums(); track p) {
                <button class="page-btn" [class.active]="p===page()" (click)="page.set(p)">{{ p }}</button>
              }
              <button class="page-btn" [disabled]="page()===totalPages()" (click)="page.set(page()+1)">›</button>
            </div>
          </div>
        }
      </div>
    </div>
  `
})
export class OrdersListComponent implements OnInit {
  private svc = inject(OrderService);

  orders = signal<OrderSummary[]>([]);
  loading = signal(true);
  search = '';
  filterStatus = '';
  filterType = '';
  page = signal(1);
  pageSize = 15;
  STATUS_LABELS = STATUS_LABELS;

  statusOptions = Object.keys(STATUS_LABELS);

  filtered = computed(() => {
    let list = this.orders();
    if (this.search) {
      const q = this.search.toLowerCase();
      list = list.filter(o => o.orderNumber.toLowerCase().includes(q));
    }
    if (this.filterStatus) list = list.filter(o => o.status === this.filterStatus);
    if (this.filterType) list = list.filter(o => o.transactionType === this.filterType);
    return list;
  });

  totalPages = computed(() => Math.max(1, Math.ceil(this.filtered().length / this.pageSize)));
  pageStart = computed(() => (this.page() - 1) * this.pageSize);
  pageEnd = computed(() => Math.min(this.pageStart() + this.pageSize, this.filtered().length));
  paginated = computed(() => this.filtered().slice(this.pageStart(), this.pageEnd()));
  pageNums = computed(() => {
    const total = this.totalPages(), cur = this.page(), nums: number[] = [];
    for (let i = Math.max(1, cur - 2); i <= Math.min(total, cur + 2); i++) nums.push(i);
    return nums;
  });

  ngOnInit() {
    this.svc.getOrders().subscribe({
      next: o => { this.orders.set(o); this.loading.set(false); },
      error: () => this.loading.set(false)
    });
  }

  clearFilters() { this.search = ''; this.filterStatus = ''; this.filterType = ''; this.page.set(1); }
  badgeClass(s: string) { return badgeClass(s); }
  formatDate(d: string) { return new Date(d).toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' }); }
}
