import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { OrderService } from '../../services/order.service';
import { UnderwritingReview } from '../../models/order.model';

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
  .btn-done { background: #137333; color: white; padding: 10px 18px; border-radius: 6px; text-decoration: none; font-size: 13px; font-weight: 500; }
  .card { background: white; border-radius: 8px; padding: 20px; box-shadow: 0 1px 4px rgba(0,0,0,0.08); margin-bottom: 20px; }
  .card h2 { margin: 0 0 14px; font-size: 16px; color: #333; border-bottom: 1px solid #eee; padding-bottom: 10px; }
  .uw-header-row { display: flex; align-items: center; gap: 12px; border-bottom: 1px solid #eee; padding-bottom: 10px; margin-bottom: 14px; }
  .uw-header-row h2 { margin: 0; border: none; padding: 0; }
  .hint { color: #666; font-size: 13px; margin: -6px 0 16px; line-height: 1.6; }
  .hint code { background: #f5f5f5; padding: 1px 6px; border-radius: 4px; font-size: 12px; }
  .detail-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 10px; margin-bottom: 16px; }
  .detail-item { display: flex; flex-direction: column; gap: 2px; }
  .detail-item.full { grid-column: span 2; }
  .lbl { font-size: 11px; font-weight: 600; color: #888; text-transform: uppercase; }
  .flag-badge { background: #fce8e6; color: #c5221f; padding: 1px 6px; border-radius: 8px; font-size: 11px; font-weight: 600; margin-left: 6px; }
  .req-title { font-size: 13px; font-weight: 600; color: #555; margin: 14px 0 8px; }
  .req-row { display: flex; align-items: center; justify-content: space-between; gap: 8px; padding: 6px 0; border-bottom: 1px solid #f5f5f5; font-size: 13px; }
  .req-desc { flex: 1; }
  .badge { padding: 2px 8px; border-radius: 10px; font-size: 11px; font-weight: 600; }
  .badge-inprogress { background: #e8f0fe; color: #1a73e8; }
  .badge-approved { background: #e6f4ea; color: #137333; }
  .badge-conditionalapproval { background: #fef7e0; color: #b06000; }
  .badge-escalated { background: #fce8e6; color: #c5221f; }
  .badge-open { background: #fce8e6; color: #c5221f; }
  .badge-cleared { background: #e6f4ea; color: #137333; }
  .badge-waived { background: #f3e8fd; color: #6a1b9a; }
  .checkbox-row { display: flex; align-items: center; gap: 8px; }
  .form-row { display: grid; grid-template-columns: 1fr 1fr; gap: 16px; margin-bottom: 16px; }
  .field { display: flex; flex-direction: column; gap: 5px; }
  .field label { font-size: 12px; font-weight: 600; color: #555; }
  .field input[type=text], .field input[type=number], .field select, .field textarea { padding: 8px 10px; border: 1px solid #ddd; border-radius: 5px; font-size: 13px; outline: none; }
  .field input:focus, .field select:focus, .field textarea:focus { border-color: #1a73e8; }
  .actions { display: flex; gap: 8px; justify-content: flex-end; }
  .btn-primary { background: #1a73e8; color: white; border: none; border-radius: 5px; padding: 8px 18px; font-size: 13px; font-weight: 500; cursor: pointer; }
  .btn-approve { background: #137333; color: white; border: none; border-radius: 5px; padding: 8px 18px; font-size: 13px; font-weight: 500; cursor: pointer; }
  .btn-primary:disabled, .btn-approve:disabled { opacity: 0.6; cursor: not-allowed; }
  .error-msg { background: #fce8e6; color: #c5221f; padding: 8px 12px; border-radius: 5px; font-size: 13px; margin-bottom: 8px; }
  .approved-banner { background: #e6f4ea; color: #137333; border-radius: 8px; padding: 16px 20px; font-weight: 600; font-size: 15px; text-align: center; }
`;

@Component({
  selector: 'app-underwriting',
  standalone: true,
  imports: [CommonModule, RouterLink, ReactiveFormsModule],
  template: `
    <div class="stage-page">
      <div class="breadcrumb">
        <a [routerLink]="['/orders', id()]">← Back to Order {{ orderNumber() }}</a>
      </div>

      <div class="stage-header">
        <div>
          <div class="stage-badge">NCS Step 8 of 18</div>
          <h1>Underwriting Review</h1>
          <p class="stage-desc">
            The underwriter evaluates the risk of issuing title insurance. High-liability transactions
            or complex title issues may require senior underwriter sign-off before the policy is issued.
            Step 8 (PAPI pricing) is an external system — we jump from Commitment directly to Underwriting.
          </p>
        </div>
        <div class="nav-buttons">
          <a [routerLink]="['/orders', id(), 'commitment']" class="btn-prev">← Commitment</a>
          <a [routerLink]="['/orders', id()]" class="btn-done">Return to Order</a>
        </div>
      </div>

      @if (review()) {
        <div class="card">
          <div class="uw-header-row">
            <h2>Underwriting Review</h2>
            <span class="badge badge-{{ review()!.status.toLowerCase() }}">{{ review()!.status }}</span>
          </div>
          <div class="detail-grid">
            @if (review()!.underwriterName) {
              <div class="detail-item"><span class="lbl">Underwriter</span><span>{{ review()!.underwriterName }}</span></div>
            }
            <div class="detail-item">
              <span class="lbl">Liability Amount</span>
              <span>
                {{ review()!.liabilityAmount ? (review()!.liabilityAmount | currency) : '—' }}
                @if (review()!.liabilityAboveThreshold) {
                  <span class="flag-badge">Above Threshold</span>
                }
              </span>
            </div>
            @if (review()!.riskSummary) {
              <div class="detail-item full"><span class="lbl">Risk Summary</span><span>{{ review()!.riskSummary }}</span></div>
            }
            @if (review()!.approvalNotes) {
              <div class="detail-item full"><span class="lbl">Approval Notes</span><span>{{ review()!.approvalNotes }}</span></div>
            }
          </div>
          @if (review()!.requirements.length > 0) {
            <h3 class="req-title">Requirements ({{ review()!.openRequirements }} open / {{ review()!.totalRequirements }} total)</h3>
            @for (r of review()!.requirements; track r.id) {
              <div class="req-row">
                <span class="req-desc">{{ r.description }}</span>
                <span class="badge badge-{{ r.status.toLowerCase() }}">{{ r.status }}</span>
              </div>
            }
          }
        </div>

        @if (review()!.status !== 'Approved') {
          <div class="card">
            <h2>Update Decision</h2>
            <form [formGroup]="updateForm" (ngSubmit)="submitUpdate()">
              <div class="form-row">
                <div class="field">
                  <label>Decision</label>
                  <select formControlName="status">
                    <option value="Approved">Approved</option>
                    <option value="ConditionalApproval">Conditional Approval</option>
                    <option value="Escalated">Escalated to Senior Underwriter</option>
                  </select>
                </div>
                <div class="field">
                  <label>Approval Notes</label>
                  <input type="text" formControlName="approvalNotes" placeholder="e.g. Standard risk profile, approved" />
                </div>
              </div>
              <div class="field" style="margin-bottom:14px">
                <label>Risk Summary</label>
                <textarea formControlName="riskSummary" rows="2" placeholder="Updated risk summary…"></textarea>
              </div>
              @if (updateError()) { <div class="error-msg">{{ updateError() }}</div> }
              <div class="actions">
                <button type="submit" class="btn-approve" [disabled]="updateSaving()">
                  {{ updateSaving() ? 'Saving…' : 'Submit Decision' }}
                </button>
              </div>
            </form>
          </div>
        } @else {
          <div class="approved-banner">
            Underwriting Approved — Order is ready to proceed to closing.
          </div>
        }

      } @else {
        <div class="card">
          <h2>Start Underwriting Review</h2>
          <form [formGroup]="createForm" (ngSubmit)="submitCreate()">
            <div class="form-row">
              <div class="field">
                <label>Underwriter Name</label>
                <input type="text" formControlName="underwriterName" placeholder="e.g. Faisal Mehmood" />
              </div>
              <div class="field">
                <label>Liability Amount</label>
                <input type="number" formControlName="liabilityAmount" placeholder="Same as policy amount" />
              </div>
            </div>
            <div class="field" style="margin-bottom:14px">
              <div class="checkbox-row">
                <input type="checkbox" id="threshold" formControlName="liabilityAboveThreshold" />
                <label for="threshold" style="font-weight:normal;font-size:13px">Liability is above underwriting threshold (requires senior approval)</label>
              </div>
            </div>
            <div class="field" style="margin-bottom:14px">
              <label>Risk Summary</label>
              <textarea formControlName="riskSummary" rows="3" placeholder="e.g. Standard commercial purchase, no elevated risk factors…"></textarea>
            </div>
            @if (createError()) { <div class="error-msg">{{ createError() }}</div> }
            <div class="actions">
              <button type="submit" class="btn-primary" [disabled]="createSaving()">
                {{ createSaving() ? 'Starting…' : 'Start Underwriting Review' }}
              </button>
            </div>
          </form>
        </div>
      }
    </div>
  `,
  styles: [STAGE_STYLES],
})
export class UnderwritingComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private orderService = inject(OrderService);
  private fb = inject(FormBuilder);

  id = signal('');
  orderNumber = signal('');
  review = signal<UnderwritingReview | null>(null);
  createSaving = signal(false);
  createError = signal<string | null>(null);
  updateSaving = signal(false);
  updateError = signal<string | null>(null);

  createForm = this.fb.group({
    underwriterName: [''],
    riskSummary: [''],
    liabilityAboveThreshold: [false],
    liabilityAmount: [null as number | null],
  });

  updateForm = this.fb.group({
    status: ['Approved'],
    riskSummary: [''],
    approvalNotes: [''],
  });

  ngOnInit() {
    const id = this.route.snapshot.paramMap.get('id')!;
    this.id.set(id);
    this.orderService.getOrder(id).subscribe(o => this.orderNumber.set(o.orderNumber));
    this.orderService.getCommitment(id).subscribe({
      next: c => { if (c?.insuredAmount) this.createForm.patchValue({ liabilityAmount: c.insuredAmount }); },
      error: () => {},
    });
    this.loadReview();
  }

  loadReview() {
    this.orderService.getUnderwriting(this.id()).subscribe({
      next: r => this.review.set(r),
      error: () => this.review.set(null),
    });
  }

  submitCreate() {
    this.createSaving.set(true);
    this.createError.set(null);
    const v = this.createForm.value;
    this.orderService.createUnderwritingReview(this.id(), {
      underwriterName: v.underwriterName || undefined,
      riskSummary: v.riskSummary || undefined,
      liabilityAboveThreshold: v.liabilityAboveThreshold ?? false,
      liabilityAmount: v.liabilityAmount || undefined,
    }).subscribe({
      next: () => { this.createSaving.set(false); this.loadReview(); },
      error: () => { this.createError.set('Failed to start underwriting.'); this.createSaving.set(false); },
    });
  }

  submitUpdate() {
    this.updateSaving.set(true);
    this.updateError.set(null);
    const v = this.updateForm.value;
    this.orderService.updateUnderwritingReview(this.id(), {
      status: v.status!,
      riskSummary: v.riskSummary || undefined,
      approvalNotes: v.approvalNotes || undefined,
    }).subscribe({
      next: () => { this.updateSaving.set(false); this.loadReview(); },
      error: () => { this.updateError.set('Failed to update review.'); this.updateSaving.set(false); },
    });
  }
}
