import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { OrderService } from '../../services/order.service';
import { TitleCommitment } from '../../models/order.model';

const STAGE_STYLES = `
  .stage-page { max-width: 1000px; margin: 0 auto; padding: 24px; }
  .breadcrumb { margin-bottom: 12px; font-size: 14px; }
  .breadcrumb a { color: #1a73e8; text-decoration: none; }
  .stage-badge { display: inline-block; background: #e8f0fe; color: #1a73e8; font-size: 12px; font-weight: 700; padding: 3px 10px; border-radius: 20px; margin-bottom: 8px; }
  .stage-header { display: flex; justify-content: space-between; align-items: flex-start; margin-bottom: 24px; gap: 16px; }
  .stage-header h1 { margin: 0 0 8px; font-size: 24px; color: #1a1a2e; }
  .stage-desc { color: #666; font-size: 14px; max-width: 600px; margin: 0; line-height: 1.5; }
  .nav-buttons { display: flex; gap: 10px; align-items: center; flex-shrink: 0; }
  .btn-next { background: #1a73e8; color: white; padding: 10px 18px; border-radius: 6px; text-decoration: none; font-size: 13px; font-weight: 500; }
  .btn-prev { background: white; color: #666; border: 1px solid #ddd; padding: 10px 16px; border-radius: 6px; text-decoration: none; font-size: 13px; }
  .card { background: white; border-radius: 8px; padding: 20px; box-shadow: 0 1px 4px rgba(0,0,0,0.08); margin-bottom: 20px; }
  .card h2 { margin: 0 0 14px; font-size: 16px; color: #333; border-bottom: 1px solid #eee; padding-bottom: 10px; }
  .commit-header-row { display: flex; align-items: center; gap: 12px; border-bottom: 1px solid #eee; padding-bottom: 10px; margin-bottom: 14px; }
  .commit-header-row h2 { margin: 0; border: none; padding: 0; }
  .hint { color: #666; font-size: 13px; margin: -6px 0 16px; line-height: 1.6; }
  .hint code { background: #f5f5f5; padding: 1px 6px; border-radius: 4px; font-size: 12px; }
  .detail-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 10px; margin-bottom: 16px; }
  .detail-item { display: flex; flex-direction: column; gap: 2px; }
  .lbl { font-size: 11px; font-weight: 600; color: #888; text-transform: uppercase; }
  .sched-title { font-size: 13px; font-weight: 600; color: #555; margin: 14px 0 8px; }
  .sched-row { display: flex; align-items: center; gap: 8px; padding: 6px 0; border-bottom: 1px solid #f5f5f5; font-size: 13px; }
  .sched-num { font-weight: 600; color: #888; min-width: 24px; }
  .sched-desc { flex: 1; color: #333; }
  .badge { padding: 2px 8px; border-radius: 10px; font-size: 11px; font-weight: 600; }
  .badge-draft { background: #f5f5f5; color: #666; }
  .badge-pendingreview { background: #fff3e0; color: #e65100; }
  .badge-issued { background: #e6f4ea; color: #137333; }
  .badge-revised { background: #e8f0fe; color: #1a73e8; }
  .badge-open { background: #fce8e6; color: #c5221f; }
  .badge-cleared { background: #e6f4ea; color: #137333; }
  .badge-inprogress { background: #e8f0fe; color: #1a73e8; }
  .badge-waived { background: #f3e8fd; color: #6a1b9a; }
  .form-row { display: grid; grid-template-columns: 1fr 1fr; gap: 16px; margin-bottom: 16px; }
  .field { display: flex; flex-direction: column; gap: 5px; }
  .field label { font-size: 12px; font-weight: 600; color: #555; }
  .field input, .field select, .field textarea { padding: 8px 10px; border: 1px solid #ddd; border-radius: 5px; font-size: 13px; outline: none; }
  .field input:focus, .field select:focus, .field textarea:focus { border-color: #1a73e8; }
  .actions { display: flex; gap: 8px; justify-content: flex-end; }
  .btn-primary { background: #1a73e8; color: white; border: none; border-radius: 5px; padding: 8px 18px; font-size: 13px; font-weight: 500; cursor: pointer; }
  .btn-primary:disabled { opacity: 0.6; cursor: not-allowed; }
  .error-msg { background: #fce8e6; color: #c5221f; padding: 8px 12px; border-radius: 5px; font-size: 13px; margin-bottom: 8px; }
`;

@Component({
  selector: 'app-commitment',
  standalone: true,
  imports: [CommonModule, RouterLink, ReactiveFormsModule],
  template: `
    <div class="stage-page">
      <div class="breadcrumb">
        <a [routerLink]="['/orders', id()]">← Back to Order {{ orderNumber() }}</a>
      </div>

      <div class="stage-header">
        <div>
          <div class="stage-badge">NCS Step 7 of 18</div>
          <h1>Title Commitment</h1>
          <p class="stage-desc">
            The title commitment (ALTA Form) is the formal offer to issue a title insurance policy.
            It lists Schedule A (property/vesting/amount), Schedule B-I (requirements), and Schedule B-II (exceptions).
          </p>
        </div>
        <div class="nav-buttons">
          <a [routerLink]="['/orders', id(), 'examination']" class="btn-prev">← Examination</a>
          <a [routerLink]="['/orders', id(), 'underwriting']" class="btn-next">Next: Underwriting →</a>
        </div>
      </div>

      @if (commitment()) {
        <!-- Commitment exists — show details and update form -->
        <div class="card">
          <div class="commit-header-row">
            <h2>Commitment {{ commitment()!.commitmentNumber }}</h2>
            <span class="badge badge-{{ commitment()!.status.toLowerCase() }}">{{ commitment()!.status }}</span>
          </div>
          <div class="detail-grid">
            @if (commitment()!.proposedInsured) {
              <div class="detail-item"><span class="lbl">Proposed Insured</span><span>{{ commitment()!.proposedInsured }}</span></div>
            }
            @if (commitment()!.insuredAmount) {
              <div class="detail-item"><span class="lbl">Insured Amount</span><span>{{ commitment()!.insuredAmount | currency }}</span></div>
            }
            @if (commitment()!.vestingAfterClosing) {
              <div class="detail-item"><span class="lbl">Vesting After Closing</span><span>{{ commitment()!.vestingAfterClosing }}</span></div>
            }
            @if (commitment()!.issuedBy) {
              <div class="detail-item"><span class="lbl">Issued By</span><span>{{ commitment()!.issuedBy }}</span></div>
            }
          </div>
          @if (commitment()!.scheduleBI.length > 0) {
            <h3 class="sched-title">Schedule B-I — Requirements ({{ commitment()!.openRequirements }} open)</h3>
            @for (item of commitment()!.scheduleBI; track item.id) {
              <div class="sched-row">
                <span class="sched-num">{{ item.itemNumber }}.</span>
                <span class="sched-desc">{{ item.description }}</span>
                <span class="badge badge-{{ item.status.toLowerCase() }}">{{ item.status }}</span>
              </div>
            }
          }
          @if (commitment()!.scheduleBII.length > 0) {
            <h3 class="sched-title" style="margin-top:14px">Schedule B-II — Exceptions</h3>
            @for (item of commitment()!.scheduleBII; track item.id) {
              <div class="sched-row">
                <span class="sched-num">{{ item.itemNumber }}.</span>
                <span class="sched-desc">{{ item.description }}</span>
              </div>
            }
          }
        </div>

        <!-- Update commitment status -->
        @if (commitment()!.status !== 'Issued') {
          <div class="card">
            <h2>Issue / Update Commitment</h2>
            <form [formGroup]="updateForm" (ngSubmit)="submitUpdate()">
              <div class="form-row">
                <div class="field">
                  <label>Status</label>
                  <select formControlName="status">
                    <option value="PendingReview">Pending Review</option>
                    <option value="Issued">Issued</option>
                    <option value="Revised">Revised</option>
                  </select>
                </div>
                <div class="field">
                  <label>Issued By</label>
                  <input type="text" formControlName="issuedBy" placeholder="Title officer name" />
                </div>
              </div>
              <div class="field" style="margin-bottom:14px">
                <label>Notes</label>
                <textarea formControlName="notes" rows="2" placeholder="Optional notes…"></textarea>
              </div>
              @if (updateError()) { <div class="error-msg">{{ updateError() }}</div> }
              <div class="actions">
                <button type="submit" class="btn-primary" [disabled]="updateSaving()">
                  {{ updateSaving() ? 'Saving…' : 'Update Commitment' }}
                </button>
              </div>
            </form>
          </div>
        }

      } @else {
        <!-- Issue new commitment -->
        <div class="card">
          <h2>Issue Title Commitment</h2>
          <form [formGroup]="createForm" (ngSubmit)="submitCreate()">
            <div class="form-row">
              <div class="field">
                <label>Proposed Insured</label>
                <input type="text" formControlName="proposedInsured" placeholder="e.g. John Smith" />
              </div>
              <div class="field">
                <label>Insured Amount</label>
                <input type="number" formControlName="insuredAmount" placeholder="0.00" />
              </div>
            </div>
            <div class="form-row">
              <div class="field">
                <label>Vesting After Closing</label>
                <input type="text" formControlName="vestingAfterClosing" placeholder="e.g. John Smith, a single man" />
              </div>
              <div class="field"></div>
            </div>
            <div class="field" style="margin-bottom:14px">
              <label>Legal Description</label>
              <textarea formControlName="legalDescription" rows="2" placeholder="Property legal description…"></textarea>
            </div>
            <div class="field" style="margin-bottom:14px">
              <label>Notes</label>
              <textarea formControlName="notes" rows="2" placeholder="Optional notes…"></textarea>
            </div>
            @if (createError()) { <div class="error-msg">{{ createError() }}</div> }
            <div class="actions">
              <button type="submit" class="btn-primary" [disabled]="createSaving()">
                {{ createSaving() ? 'Creating…' : 'Issue Commitment' }}
              </button>
            </div>
          </form>
        </div>
      }
    </div>
  `,
  styles: [STAGE_STYLES],
})
export class CommitmentComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private orderService = inject(OrderService);
  private fb = inject(FormBuilder);

  id = signal('');
  orderNumber = signal('');
  commitment = signal<TitleCommitment | null>(null);
  createSaving = signal(false);
  createError = signal<string | null>(null);
  updateSaving = signal(false);
  updateError = signal<string | null>(null);

  createForm = this.fb.group({
    proposedInsured: [''],
    insuredAmount: [null as number | null],
    vestingAfterClosing: [''],
    legalDescription: [''],
    notes: [''],
  });

  updateForm = this.fb.group({
    status: ['Issued'],
    issuedBy: [''],
    notes: [''],
  });

  ngOnInit() {
    const id = this.route.snapshot.paramMap.get('id')!;
    this.id.set(id);
    this.orderService.getOrder(id).subscribe(o => {
      this.orderNumber.set(o.orderNumber);
      const buyer = o.parties?.find((p: any) => p.role === 'Buyer');
      this.createForm.patchValue({
        proposedInsured: buyer?.partyName ?? '',
        insuredAmount: (o as any).purchasePrice ?? null,
      });
    });
    this.loadCommitment();
  }

  loadCommitment() {
    this.orderService.getCommitment(this.id()).subscribe({
      next: c => this.commitment.set(c),
      error: () => this.commitment.set(null),
    });
  }

  submitCreate() {
    this.createSaving.set(true);
    this.createError.set(null);
    const v = this.createForm.value;
    const commitmentNumber = `CMT-${new Date().toISOString().slice(0,10).replace(/-/g,'')}` +
      `-${Math.random().toString(36).slice(2,8).toUpperCase()}`;
    this.orderService.createCommitment(this.id(), {
      commitmentNumber,
      insuredAmount: v.insuredAmount || undefined,
      proposedInsured: v.proposedInsured || undefined,
      vestingAfterClosing: v.vestingAfterClosing || undefined,
      legalDescription: v.legalDescription || undefined,
      notes: v.notes || undefined,
    }).subscribe({
      next: () => { this.createSaving.set(false); this.loadCommitment(); },
      error: () => { this.createError.set('Failed to create commitment.'); this.createSaving.set(false); },
    });
  }

  submitUpdate() {
    this.updateSaving.set(true);
    this.updateError.set(null);
    const v = this.updateForm.value;
    this.orderService.updateCommitment(this.id(), {
      status: v.status!,
      issuedBy: v.issuedBy || undefined,
      notes: v.notes || undefined,
    }).subscribe({
      next: () => { this.updateSaving.set(false); this.loadCommitment(); },
      error: () => { this.updateError.set('Failed to update commitment.'); this.updateSaving.set(false); },
    });
  }
}
