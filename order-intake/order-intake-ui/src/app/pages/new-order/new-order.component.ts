import { Component, signal, inject, OnInit } from '@angular/core';
import { Router, RouterLink, ActivatedRoute } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { OrderService } from '../../services/order.service';

@Component({
  selector: 'app-new-order',
  imports: [FormsModule, RouterLink],
  template: `
    <div style="padding:24px">
      <div class="page-header">
        <div>
          <div class="page-title">New Order</div>
          <div class="page-sub">
            @if (demoRunning()) { 🤖 Auto Demo — filling in order details... }
            @else { NCS TitleFlow — Stage 1–3 Order Intake Workflow }
          </div>
        </div>
        <a routerLink="/orders" class="btn btn-secondary">Cancel</a>
      </div>

      <!-- Demo status bar -->
      @if (demoRunning()) {
        <div class="demo-status-bar" style="margin:-24px -24px 20px;border-radius:0">
          <div class="dsb-dot" [class.paused]="demoPaused()"></div>
          <div class="dsb-step">{{ demoStep() }}</div>
          <div style="margin-left:auto;display:flex;gap:8px">
            <button class="btn btn-sm" [style]="demoPaused() ? 'background:#2563eb;color:#fff' : 'background:#d97706;color:#fff'"
              (click)="demoPaused.set(!demoPaused())">{{ demoPaused() ? '▶ Resume' : '⏸ Pause' }}</button>
            <button class="btn btn-danger btn-sm" (click)="demoRunning.set(false)">■ Stop</button>
          </div>
        </div>
      }


      <div class="wizard-container">
        <!-- Step indicators -->
        <div class="wizard-steps">
          @for (s of steps; track s.label; let i = $index) {
            <div class="wizard-step" [class.active]="currentStep()===i" [class.done]="currentStep()>i">
              <div class="wizard-step-num">{{ currentStep() > i ? '✓' : (i+1) }}</div>
              <div class="wizard-step-label">{{ s.label }}</div>
            </div>
          }
        </div>

        <div class="card">
          @if (error()) { <div class="alert alert-danger" style="margin-bottom:16px">{{ error() }}</div> }

          <!-- ── Step 0: Order Setup ── triggers the Elsa workflow ───────────── -->
          @if (currentStep() === 0) {
            <div class="section-title">Order Setup</div>
            <div class="form-row form-row-2">
              <div class="form-group">
                <label class="form-label">Transaction Type *</label>
                <select class="form-control" [ngModel]="orderType()" (ngModelChange)="orderType.set($event)">
                  <option value="Purchase">Purchase</option>
                  <option value="Refinance">Refinance</option>
                  <option value="Construction">Construction</option>
                  <option value="HELOCEquity">HELOC / Equity</option>
                  <option value="CommercialAcquisition">Commercial Acquisition</option>
                  <option value="Sale1031Exchange">1031 Exchange</option>
                  <option value="REO">REO</option>
                </select>
              </div>
              <div class="form-group">
                <label class="form-label">State *</label>
                <select class="form-control" [ngModel]="orderState()" (ngModelChange)="orderState.set($event)">
                  @for (s of states; track s) { <option [value]="s">{{ s }}</option> }
                </select>
              </div>
            </div>
            <div class="form-group">
              <label class="form-label">Purchase Price</label>
              <input class="form-control" type="number" [ngModel]="orderPrice()" (ngModelChange)="orderPrice.set($event)"
                [class.demo-active]="demoRunning()" placeholder="e.g. 850000" style="max-width:280px" />
            </div>
          }

          <!-- ── Step 1: Customer Info ── resumes Elsa at WaitStep1 ─────────── -->
          @if (currentStep() === 1) {
            <div class="section-title">Customer Info</div>
            <div class="form-row form-row-2">
              <div class="form-group">
                <label class="form-label">Customer / Company Name *</label>
                <input class="form-control" [ngModel]="customerName()" (ngModelChange)="customerName.set($event)"
                  [class.demo-active]="demoRunning()" placeholder="e.g. GlobalTech Properties LLC" />
              </div>
              <div class="form-group">
                <label class="form-label">Contact Email</label>
                <input class="form-control" type="email" [ngModel]="customerEmail()" (ngModelChange)="customerEmail.set($event)"
                  [class.demo-active]="demoRunning()" placeholder="closing@example.com" />
              </div>
            </div>
          }

          <!-- ── Step 2: Parties ── resumes Elsa at WaitStep2 ─────────────── -->
          @if (currentStep() === 2) {
            <div class="section-title">Primary Party</div>
            <div class="form-row form-row-2">
              <div class="form-group">
                <label class="form-label">Party Name *</label>
                <input class="form-control" [ngModel]="partyName()" (ngModelChange)="partyName.set($event)"
                  [class.demo-active]="demoRunning()" placeholder="e.g. GlobalTech Properties LLC" />
              </div>
              <div class="form-group">
                <label class="form-label">Party Type</label>
                <select class="form-control" [ngModel]="partyType()" (ngModelChange)="partyType.set($event)">
                  <option value="Individual">Individual</option>
                  <option value="Company">Company / LLC</option>
                  <option value="LawFirm">Law Firm</option>
                  <option value="Bank">Bank / Lender</option>
                  <option value="TitleCompany">Title Company</option>
                </select>
              </div>
            </div>
            <div class="form-row form-row-2">
              <div class="form-group">
                <label class="form-label">Role</label>
                <select class="form-control" [ngModel]="partyRole()" (ngModelChange)="partyRole.set($event)">
                  <option value="Buyer">Buyer</option>
                  <option value="Seller">Seller</option>
                  <option value="BorrowingEntity">Borrowing Entity</option>
                  <option value="Lender">Lender</option>
                  <option value="SettlementAgent">Settlement Agent</option>
                </select>
              </div>
              <div class="form-group">
                <label class="form-label">Email</label>
                <input class="form-control" type="email" [ngModel]="partyEmail()" (ngModelChange)="partyEmail.set($event)"
                  [class.demo-active]="demoRunning()" placeholder="closing@example.com" />
              </div>
            </div>
            <div class="form-group">
              <label class="form-label">Phone</label>
              <input class="form-control" [ngModel]="partyPhone()" (ngModelChange)="partyPhone.set($event)"
                [class.demo-active]="demoRunning()" placeholder="(555) 000-0000" style="max-width:240px" />
            </div>
          }

          <!-- ── Step 3: Property ── resumes Elsa at WaitStep3Property ──────── -->
          @if (currentStep() === 3) {
            <div class="section-title">Property Details</div>
            <div class="form-row form-row-2">
              <div class="form-group">
                <label class="form-label">Address Line 1 *</label>
                <input class="form-control" [ngModel]="propAddress()" (ngModelChange)="propAddress.set($event)"
                  [class.demo-active]="demoRunning()" placeholder="123 Main St" />
              </div>
              <div class="form-group">
                <label class="form-label">Property Type</label>
                <select class="form-control" [ngModel]="propType()" (ngModelChange)="propType.set($event)">
                  <option value="Commercial">Commercial</option>
                  <option value="Industrial">Industrial</option>
                  <option value="Office">Office</option>
                  <option value="Retail">Retail</option>
                  <option value="MultiFamily">Multi-Family</option>
                  <option value="Land">Land</option>
                  <option value="Mixed">Mixed Use</option>
                </select>
              </div>
            </div>
            <div class="form-row form-row-3">
              <div class="form-group">
                <label class="form-label">City</label>
                <input class="form-control" [ngModel]="propCity()" (ngModelChange)="propCity.set($event)"
                  [class.demo-active]="demoRunning()" placeholder="City" />
              </div>
              <div class="form-group">
                <label class="form-label">State</label>
                <select class="form-control" [ngModel]="propState()" (ngModelChange)="propState.set($event)">
                  @for (s of states; track s) { <option [value]="s">{{ s }}</option> }
                </select>
              </div>
              <div class="form-group">
                <label class="form-label">ZIP Code</label>
                <input class="form-control" [ngModel]="propZip()" (ngModelChange)="propZip.set($event)"
                  [class.demo-active]="demoRunning()" placeholder="12345" />
              </div>
            </div>
            <div class="form-group">
              <label class="form-label">Parcel Number</label>
              <input class="form-control" [ngModel]="propParcel()" (ngModelChange)="propParcel.set($event)"
                [class.demo-active]="demoRunning()" placeholder="e.g. PAR-2026-10342" style="max-width:280px" />
            </div>
          }

          <!-- ── Step 4: Financing ── resumes Elsa at WaitStep3Loan → Finish ── -->
          @if (currentStep() === 4) {
            <div class="section-title">Financing (Optional)</div>
            <div class="form-row form-row-2">
              <div class="form-group">
                <label class="form-label">Lender Name</label>
                <input class="form-control" [ngModel]="loanLender()" (ngModelChange)="loanLender.set($event)"
                  [class.demo-active]="demoRunning()" placeholder="e.g. First National Bank" />
              </div>
              <div class="form-group">
                <label class="form-label">Loan Amount</label>
                <input class="form-control" type="number" [ngModel]="loanAmount()" (ngModelChange)="loanAmount.set($event)"
                  [class.demo-active]="demoRunning()" placeholder="Leave blank for all-cash" />
              </div>
            </div>
            @if (loanAmount()) {
              <div class="form-row form-row-2">
                <div class="form-group">
                  <label class="form-label">Loan Type</label>
                  <select class="form-control" [ngModel]="loanType()" (ngModelChange)="loanType.set($event)">
                    <option value="Commercial">Commercial</option>
                    <option value="Conventional">Conventional</option>
                    <option value="Bridge">Bridge</option>
                    <option value="Construction">Construction</option>
                    <option value="FHA">FHA</option>
                    <option value="VA">VA</option>
                  </select>
                </div>
                <div class="form-group">
                  <label class="form-label">Lien Position</label>
                  <select class="form-control" [ngModel]="loanLien()" (ngModelChange)="loanLien.set($event)">
                    <option value="First">First</option>
                    <option value="Second">Second</option>
                    <option value="Third">Third</option>
                  </select>
                </div>
              </div>
            }

            <!-- Review summary on the final step -->
            <div style="margin-top:20px;padding-top:16px;border-top:1px solid var(--border)">
              <div class="section-title" style="font-size:13px;margin-bottom:12px">Order Summary</div>
              <div class="info-grid" style="gap:12px">
                <div><div class="info-label">Order Number</div><div class="info-value" style="font-weight:600;color:var(--primary)">{{ orderNumber() }}</div></div>
                <div><div class="info-label">Transaction</div><div class="info-value">{{ orderType() }} · {{ orderState() }}</div></div>
                <div><div class="info-label">Customer</div><div class="info-value">{{ customerName() || '—' }}</div></div>
                <div><div class="info-label">Party</div><div class="info-value">{{ partyName() || '—' }} ({{ partyRole() }})</div></div>
                <div><div class="info-label">Property</div><div class="info-value">{{ propAddress() || '—' }}, {{ propCity() }} {{ propState() }}</div></div>
                <div><div class="info-label">Purchase Price</div><div class="info-value" style="font-weight:600">{{ orderPrice() ? ('$' + orderPrice()!.toLocaleString()) : 'Not specified' }}</div></div>
              </div>
            </div>
          }

          <!-- Navigation -->
          <div style="display:flex;justify-content:space-between;align-items:center;margin-top:24px;padding-top:16px;border-top:1px solid var(--border)">
            <button class="btn btn-secondary" (click)="prev()"
              [style.visibility]="currentStep()>0&&!submitting()&&!demoRunning()?'visible':'hidden'">
              ← Back
            </button>

            @if (currentStep() < steps.length - 1) {
              <button class="btn btn-primary" (click)="advance()" [disabled]="submitting() || demoRunning()">
                @if (submitting()) {
                  <span class="spinner" style="width:14px;height:14px;border-width:2px;border-color:#fff3;border-top-color:#fff;display:inline-block"></span>
                  {{ stepLoadingLabels[currentStep()] }}
                } @else {
                  {{ currentStep() === 0 ? '⚡ Start Order' : 'Next' }}
                }
              </button>
            } @else {
              <button class="btn btn-success" (click)="advance()" [disabled]="submitting() || demoRunning()">
                @if (submitting()) {
                  <span class="spinner" style="width:14px;height:14px;border-width:2px;border-color:#fff3;border-top-color:#fff;display:inline-block"></span>
                  Finalising order in Elsa…
                } @else {
                  Submit order
                }
              </button>
            }
          </div>
        </div>
      </div>
    </div>
  `
})
export class NewOrderComponent implements OnInit {
  private svc = inject(OrderService);
  private router = inject(Router);
  private route = inject(ActivatedRoute);

  currentStep = signal(0);
  submitting = signal(false);
  error = signal('');
  demoRunning = signal(false);
  demoPaused = signal(false);
  demoStep = signal('');

  // Set after trigger — shared across all subsequent steps
  orderId = signal('');
  publicId = signal('');
  orderNumber = signal('');

  // ── Step 0: Order Setup (triggers workflow) ──────────────────────────────
  orderType = signal('Purchase');
  orderState = signal('TX');
  orderPrice = signal<number | undefined>(undefined);

  // ── Step 1: Customer Info ─────────────────────────────────────────────────
  customerName = signal('');
  customerEmail = signal('');

  // ── Step 2: Parties ───────────────────────────────────────────────────────
  partyName = signal('');
  partyType = signal('Company');
  partyRole = signal('Buyer');
  partyEmail = signal('');
  partyPhone = signal('');

  // ── Step 3: Property ──────────────────────────────────────────────────────
  propAddress = signal('');
  propCity = signal('');
  propState = signal('TX');
  propZip = signal('');
  propType = signal('Commercial');
  propParcel = signal('');

  // ── Step 4: Financing (optional, last step — triggers finish) ─────────────
  loanLender = signal('');
  loanAmount = signal<number | undefined>(undefined);
  loanType = signal('Commercial');
  loanLien = signal('First');

  steps = [
    { label: 'Order Setup' },
    { label: 'Customer Info' },
    { label: 'Parties' },
    { label: 'Property' },
    { label: 'Financing' },
  ];

  stepLoadingLabels = [
    'Starting Elsa workflow…',
    'Sending to Elsa (DMN routing)…',
    'Adding parties via Elsa…',
    'Adding property via Elsa…',
    'Finalising order in Elsa…',
  ];

  states = ['AL','AK','AZ','AR','CA','CO','CT','DE','FL','GA','HI','ID','IL','IN','IA','KS','KY','LA','ME','MD','MA','MI','MN','MS','MO','MT','NE','NV','NH','NJ','NM','NY','NC','ND','OH','OK','OR','PA','RI','SC','SD','TN','TX','UT','VT','VA','WA','WV','WI','WY'];

  ngOnInit() {
    const demo = this.route.snapshot.queryParamMap.get('demo') === 'true';
    if (demo) {
      this.demoRunning.set(true);
      setTimeout(() => void this.startDemo(), 600);
    }
  }

  prev() { if (this.currentStep() > 0 && !this.submitting()) this.currentStep.update(s => s - 1); }

  /**
   * Advances the wizard by calling the appropriate Elsa endpoint for this step.
   * Each click does exactly ONE real HTTP call to Elsa and waits for the real response.
   * The workflow is visibly Suspended in Elsa Studio between each step.
   */
  async advance() {
    this.error.set('');
    const step = this.currentStep();

    // Basic validation
    if (step === 0 && !this.orderType()) { this.error.set('Transaction type is required.'); return; }
    if (step === 1 && !this.customerName().trim()) { this.error.set('Customer name is required.'); return; }
    if (step === 2 && !this.partyName().trim()) { this.error.set('Party name is required.'); return; }

    this.submitting.set(true);

    try {
      if (step === 0) {
        // ── TRIGGER: Creates the Elsa workflow instance + NCS order ──────────
        // After this call returns, the instance is VISIBLE in Elsa Studio as Suspended
        const trig = await firstValueFrom(this.svc.elsaTriggerOrderIntake({
          transactionType: this.orderType(),
          state: this.orderState(),
          purchasePrice: this.orderPrice(),
        }));
        if (!trig?.orderId) throw new Error('No orderId returned — check Elsa Server at http://localhost:5115');
        this.orderId.set(trig.orderId);
        this.publicId.set(trig.publicId || '');
        this.orderNumber.set(trig.orderNumber || '');

      } else if (step === 1) {
        // ── STEP 1: Resume → UpdateOrder → Kogito ProductEligibility DMN ─────
        // After this returns, Elsa is Suspended at WaitStep2
        await firstValueFrom(this.svc.elsaStep1(this.orderId(), {
          customerName: this.customerName(),
          contactEmail: this.customerEmail() || undefined,
          transactionType: this.orderType(),
          purchasePrice: this.orderPrice(),
          propertyState: this.orderState(),
        }));

      } else if (step === 2) {
        // ── STEP 2: Resume → AddParties in NCS ───────────────────────────────
        // After this returns, Elsa is Suspended at WaitStep3Property
        await firstValueFrom(this.svc.elsaStep2Parties(this.orderId(), [{
          partyName: this.partyName(),
          role: this.partyRole(),
          partyType: this.partyType(),
          email: this.partyEmail() || undefined,
          phone: this.partyPhone() || undefined,
          isPrimary: true,
        }]));

      } else if (step === 3) {
        // ── STEP 3-PROPERTY: Resume → AddProperty in NCS ─────────────────────
        // After this returns, Elsa is Suspended at WaitStep3Loan
        await firstValueFrom(this.svc.elsaStep3Property(this.orderId(), {
          addressLine1: this.propAddress() || undefined,
          city: this.propCity() || undefined,
          state: this.propState() || this.orderState() || undefined,
          zipCode: this.propZip() || undefined,
          propertyType: this.propType() || undefined,
          parcelNumber: this.propParcel() || undefined,
        }));

      } else if (step === 4) {
        // ── STEP 3-LOAN (FINAL): Resume → AddLoan → Kogito OrderValidation ───
        //    → SubmitOrder → RabbitMQ email event → Workflow FINISHED
        await firstValueFrom(this.svc.elsaStep3Loan(this.orderId(), {
          loanAmount: this.loanAmount() || undefined,
          loanType: this.loanAmount() ? this.loanType() : undefined,
          lienPosition: this.loanAmount() ? this.loanLien() : undefined,
        }));
        this.submitting.set(false);
        this.router.navigate(['/orders', this.publicId()]);
        return;
      }

      this.submitting.set(false);
      this.currentStep.update(s => s + 1);

    } catch (err: any) {
      const msg = err?.error?.detail || err?.error?.message || err?.message
        || 'Workflow error — check Elsa Server at http://localhost:5115';
      this.error.set('Elsa Error: ' + msg);
      this.submitting.set(false);
    }
  }

  // ── Auto Demo ─────────────────────────────────────────────────────────────

  async startDemo() {
    const purchaseProfiles = [
      {
        txType: 'Purchase' as const, role: 'Buyer',
        customerName: 'GlobalTech Properties LLC', email: 'closing@globaltech.com',
        partyName: 'GlobalTech Properties LLC', phone: '(713) 555-0142',
        addr: '4801 Westheimer Rd', city: 'Houston', zip: '77056',
        state: 'TX', price: 850000, lender: 'First National Bank', loan: 680000, parcel: 'PAR-2026-10342',
      },
      {
        txType: 'Purchase' as const, role: 'Buyer',
        customerName: 'Meridian Capital Group Inc', email: 'escrow@meridiancap.com',
        partyName: 'Meridian Capital Group Inc', phone: '(214) 555-0287',
        addr: '1200 Main St', city: 'Dallas', zip: '75201',
        state: 'TX', price: 1250000, lender: 'Chase Commercial Lending', loan: 1000000, parcel: 'PAR-2026-28491',
      },
    ];
    const p = purchaseProfiles[Math.floor(Math.random() * purchaseProfiles.length)];

    // ── Step 0: Order Setup ──────────────────────────────────────────────────
    this.demoStep.set('Step 1: Order Setup — selecting transaction type and price…');
    this.currentStep.set(0);
    await this.w(1000);
    this.orderType.set(p.txType);
    await this.w(800);
    this.orderState.set(p.state);
    await this.w(800);
    this.orderPrice.set(p.price);
    await this.w(1200);

    if (!this.demoRunning()) return;
    this.demoStep.set('⚡ Starting Elsa workflow — creating order instance…');
    await this.advance();
    if (!this.orderId()) return; // trigger failed

    // ── Step 1: Customer Info ────────────────────────────────────────────────
    if (!this.demoRunning()) return;
    await this.w(1000);
    this.demoStep.set('Step 2: Customer Info — entering name and email…');
    await this.type(v => this.customerName.set(v), p.customerName, 80);
    await this.w(600);
    await this.type(v => this.customerEmail.set(v), p.email, 80);
    await this.w(1200);

    if (!this.demoRunning()) return;
    this.demoStep.set('Sending customer info to Elsa (DMN product routing)…');
    await this.advance();

    // ── Step 2: Parties ──────────────────────────────────────────────────────
    if (!this.demoRunning()) return;
    await this.w(1000);
    this.demoStep.set('Step 3: Party — entering buyer details…');
    await this.type(v => this.partyName.set(v), p.partyName, 80);
    await this.w(600);
    this.partyType.set('Company');
    await this.w(600);
    this.partyRole.set(p.role);
    await this.w(600);
    await this.type(v => this.partyEmail.set(v), p.email, 80);
    await this.w(600);
    await this.type(v => this.partyPhone.set(v), p.phone, 100);
    await this.w(1200);

    if (!this.demoRunning()) return;
    this.demoStep.set('Adding party to NCS via Elsa workflow…');
    await this.advance();

    // ── Step 3: Property ─────────────────────────────────────────────────────
    if (!this.demoRunning()) return;
    await this.w(1000);
    this.demoStep.set('Step 4: Property — entering address details…');
    await this.type(v => this.propAddress.set(v), p.addr, 80);
    await this.w(600);
    await this.type(v => this.propCity.set(v), p.city, 100);
    await this.w(600);
    this.propState.set(p.state);
    await this.w(600);
    await this.type(v => this.propZip.set(v), p.zip, 150);
    await this.w(600);
    this.propType.set('Commercial');
    await this.w(600);
    await this.type(v => this.propParcel.set(v), p.parcel, 100);
    await this.w(1200);

    if (!this.demoRunning()) return;
    this.demoStep.set('Adding property to NCS via Elsa workflow…');
    await this.advance();

    // ── Step 4: Financing ────────────────────────────────────────────────────
    if (!this.demoRunning()) return;
    await this.w(1000);
    this.demoStep.set('Step 5: Financing — entering loan details…');
    await this.type(v => this.loanLender.set(v), p.lender, 80);
    await this.w(600);
    this.loanAmount.set(p.loan);
    await this.w(600);
    this.loanType.set('Commercial');
    await this.w(600);
    this.loanLien.set('First');
    await this.w(1200);

    if (!this.demoRunning()) return;
    this.demoStep.set('Submitting final step — Kogito validation + RabbitMQ event…');
    await this.advance();
  }

  private async type(setter: (v: string) => void, text: string, msPerChar = 55) {
    setter('');
    for (let i = 1; i <= text.length; i++) {
      if (!this.demoRunning()) return;
      while (this.demoPaused() && this.demoRunning()) {
        await new Promise<void>(r => setTimeout(r, 100));
      }
      setter(text.substring(0, i));
      await new Promise<void>(r => setTimeout(r, msPerChar + Math.random() * 20 - 10));
    }
  }

  private async w(ms: number) {
    const end = Date.now() + ms;
    while (Date.now() < end) {
      if (!this.demoRunning()) return;
      while (this.demoPaused() && this.demoRunning()) {
        await new Promise<void>(r => setTimeout(r, 100));
      }
      await new Promise<void>(r => setTimeout(r, 50));
    }
  }
}
