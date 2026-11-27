import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { OrderService } from '../../services/order.service';
import { ComplianceScreening } from '../../models/order.model';

const STAGE_STYLES = `
  .stage-page { max-width: 1000px; margin: 0 auto; padding: 24px; }
  .breadcrumb { margin-bottom: 12px; font-size: 14px; }
  .breadcrumb a { color: #1a73e8; text-decoration: none; }
  .stage-badge { display: inline-block; background: #e8f0fe; color: #1a73e8; font-size: 12px; font-weight: 700; padding: 3px 10px; border-radius: 20px; margin-bottom: 8px; letter-spacing: 0.5px; }
  .stage-header { display: flex; justify-content: space-between; align-items: flex-start; margin-bottom: 24px; gap: 16px; }
  .stage-header h1 { margin: 0 0 8px; font-size: 24px; color: #1a1a2e; }
  .stage-desc { color: #666; font-size: 14px; max-width: 600px; margin: 0; line-height: 1.5; }
  .btn-next { background: #1a73e8; color: white; padding: 10px 20px; border-radius: 6px; text-decoration: none; font-size: 14px; font-weight: 500; white-space: nowrap; }
  .btn-next:hover { background: #1558b0; }
  .card { background: white; border-radius: 8px; padding: 20px; box-shadow: 0 1px 4px rgba(0,0,0,0.08); margin-bottom: 20px; }
  .card h2 { margin: 0 0 14px; font-size: 16px; color: #333; border-bottom: 1px solid #eee; padding-bottom: 10px; }
  .hint { color: #666; font-size: 13px; margin: -6px 0 16px; line-height: 1.6; }
  .hint code { background: #f5f5f5; padding: 1px 6px; border-radius: 4px; font-size: 12px; }
  .stage-table { width: 100%; border-collapse: collapse; font-size: 13px; }
  .stage-table th { text-align: left; padding: 8px 10px; background: #f8f9fa; color: #666; font-weight: 600; }
  .stage-table td { padding: 10px; border-top: 1px solid #f0f0f0; vertical-align: top; }
  .badge { padding: 2px 8px; border-radius: 10px; font-size: 11px; font-weight: 600; }
  .badge-pending { background: #fff3e0; color: #e65100; }
  .badge-passed { background: #e6f4ea; color: #137333; }
  .badge-failed { background: #fce8e6; color: #c5221f; }
  .badge-manualreview { background: #fef7e0; color: #b06000; }
  .badge-complete, .badge-inprogress { background: #e8f0fe; color: #1a73e8; }
  .badge-ordered { background: #f3e8fd; color: #6a1b9a; }
  .badge-received { background: #e8f5e9; color: #2e7d32; }
  .badge-approved { background: #e6f4ea; color: #137333; }
  .badge-draft { background: #f5f5f5; color: #666; }
  .badge-issued { background: #e6f4ea; color: #137333; }
  .badge-inprogress { background: #e8f0fe; color: #1a73e8; }
  .btn-action { background: #1a73e8; color: white; border: none; border-radius: 4px; padding: 4px 10px; font-size: 12px; cursor: pointer; }
  .btn-action:hover { background: #1558b0; }
  .done-label { font-size: 12px; color: #137333; font-weight: 600; }
  .update-row td { background: #f8f9fc; }
  .inline-form { padding: 12px; }
  .inline-fields { display: grid; grid-template-columns: repeat(4, 1fr); gap: 12px; margin-bottom: 12px; }
  .form-row { display: grid; grid-template-columns: 1fr 1fr; gap: 16px; margin-bottom: 16px; }
  .field { display: flex; flex-direction: column; gap: 5px; }
  .field label { font-size: 12px; font-weight: 600; color: #555; }
  .field input, .field select, .field textarea { padding: 8px 10px; border: 1px solid #ddd; border-radius: 5px; font-size: 13px; outline: none; }
  .field input:focus, .field select:focus { border-color: #1a73e8; }
  .inline-actions, .actions { display: flex; gap: 8px; justify-content: flex-end; margin-top: 8px; }
  .btn-primary { background: #1a73e8; color: white; border: none; border-radius: 5px; padding: 8px 18px; font-size: 13px; font-weight: 500; cursor: pointer; }
  .btn-primary:disabled { opacity: 0.6; cursor: not-allowed; }
  .btn-ghost { background: transparent; border: 1px solid #ddd; color: #666; border-radius: 5px; padding: 8px 14px; font-size: 13px; cursor: pointer; }
  .error-msg { background: #fce8e6; color: #c5221f; padding: 8px 12px; border-radius: 5px; font-size: 13px; margin-bottom: 8px; }
  .loading { text-align: center; color: #888; padding: 40px; }
`;

@Component({
  selector: 'app-screening',
  standalone: true,
  imports: [CommonModule, RouterLink, ReactiveFormsModule],
  template: `
    <div class="stage-page">
      <div class="breadcrumb">
        <a [routerLink]="['/orders', id()]">← Back to Order {{ orderNumber() }}</a>
      </div>

      <div class="stage-header">
        <div>
          <div class="stage-badge">NCS Step 4 of 18</div>
          <h1>Compliance Screening</h1>
          <p class="stage-desc">
            Each party linked to the order is screened against OFAC watchlists, AML databases,
            and identity verification systems. All screenings must pass before title search begins.
          </p>
        </div>
        <a [routerLink]="['/orders', id(), 'title-search']" class="btn btn-next">
          Next: Title Search →
        </a>
      </div>

      <!-- Existing screenings -->
      @if (screenings().length > 0) {
        <div class="card">
          <h2>Screenings ({{ screenings().length }})</h2>
          <table class="stage-table">
            <thead>
              <tr>
                <th>Type</th><th>System</th><th>Status</th><th>Result</th><th>Reviewed By</th><th>Action</th>
              </tr>
            </thead>
            <tbody>
              @for (s of screenings(); track s.id) {
                <tr>
                  <td><strong>{{ s.screeningType }}</strong></td>
                  <td>{{ s.screenedBySystem || '—' }}</td>
                  <td><span class="badge badge-{{ s.status.toLowerCase() }}">{{ s.status }}</span></td>
                  <td>{{ s.resultDetail || '—' }}</td>
                  <td>{{ s.reviewedBy || '—' }}</td>
                  <td>
                    @if (s.status === 'Pending') {
                      <button class="btn-action" (click)="openUpdateForm(s)">Update Status</button>
                    } @else {
                      <span class="done-label">✓ Done</span>
                    }
                  </td>
                </tr>
                @if (updatingId() === s.id) {
                  <tr class="update-row">
                    <td colspan="6">
                      <form [formGroup]="updateForm" (ngSubmit)="submitUpdate(s.id)" class="inline-form">
                        <div class="inline-fields">
                          <div class="field">
                            <label>New Status</label>
                            <select formControlName="status">
                              <option value="Passed">Passed — Cleared</option>
                              <option value="Failed">Failed — Blocked</option>
                              <option value="ManualReview">Manual Review Needed</option>
                            </select>
                          </div>
                          <div class="field">
                            <label>Result Detail</label>
                            <input type="text" formControlName="resultDetail" placeholder="e.g. No OFAC matches found" />
                          </div>
                          <div class="field">
                            <label>Reviewed By</label>
                            <input type="text" formControlName="reviewedBy" placeholder="Name" />
                          </div>
                          <div class="field">
                            <label>Review Notes</label>
                            <input type="text" formControlName="reviewNotes" placeholder="Optional notes" />
                          </div>
                        </div>
                        @if (error()) { <div class="error-msg">{{ error() }}</div> }
                        <div class="inline-actions">
                          <button type="button" class="btn-ghost" (click)="updatingId.set(null)">Cancel</button>
                          <button type="submit" class="btn-primary" [disabled]="saving()">
                            {{ saving() ? 'Saving…' : 'Save' }}
                          </button>
                        </div>
                      </form>
                    </td>
                  </tr>
                }
              }
            </tbody>
          </table>
        </div>
      }

      <!-- Add new screening -->
      <div class="card">
        <h2>Run New Screening</h2>
        <form [formGroup]="addForm" (ngSubmit)="submitAdd()">
          <div class="form-row">
            <div class="field">
              <label>Screening Type *</label>
              <select formControlName="screeningType">
                <option value="OFAC">OFAC — Office of Foreign Assets Control</option>
                <option value="AML">AML — Anti-Money Laundering</option>
                <option value="Identity">Identity Verification</option>
                <option value="BankVerification">Bank Account Verification</option>
              </select>
            </div>
            <div class="field">
              <label>Screened By System</label>
              <input type="text" formControlName="screenedBySystem" placeholder="e.g. LexisNexis, Acuant" />
            </div>
          </div>
          @if (addError()) { <div class="error-msg">{{ addError() }}</div> }
          <div class="actions">
            <button type="submit" class="btn-primary" [disabled]="addSaving()">
              {{ addSaving() ? 'Running…' : 'Run Screening' }}
            </button>
          </div>
        </form>
      </div>

      @if (loading()) { <div class="loading">Loading…</div> }
    </div>
  `,
  styles: [STAGE_STYLES],
})
export class ScreeningComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private orderService = inject(OrderService);
  private fb = inject(FormBuilder);

  id = signal('');
  orderNumber = signal('');
  screenings = signal<ComplianceScreening[]>([]);
  loading = signal(true);
  saving = signal(false);
  error = signal<string | null>(null);
  addSaving = signal(false);
  addError = signal<string | null>(null);
  updatingId = signal<number | null>(null);

  addForm = this.fb.group({
    screeningType: ['OFAC', Validators.required],
    screenedBySystem: ['LexisNexis'],
  });

  updateForm = this.fb.group({
    status: ['Passed', Validators.required],
    resultDetail: ['No matches found'],
    reviewedBy: [''],
    reviewNotes: [''],
  });

  ngOnInit() {
    const id = this.route.snapshot.paramMap.get('id')!;
    this.id.set(id);
    this.orderService.getOrder(id).subscribe(o => {
      this.orderNumber.set(o.orderNumber);
      this.loading.set(false);
    });
    this.loadScreenings();
  }

  loadScreenings() {
    this.orderService.getScreenings(this.route.snapshot.paramMap.get('id')!).subscribe(s => {
      this.screenings.set(s);
    });
  }

  openUpdateForm(s: ComplianceScreening) {
    this.updatingId.set(s.id);
    this.updateForm.reset({ status: 'Passed', resultDetail: 'No matches found', reviewedBy: '', reviewNotes: '' });
    this.error.set(null);
  }

  submitAdd() {
    if (this.addForm.invalid) return;
    this.addSaving.set(true);
    this.addError.set(null);
    const v = this.addForm.value;
    this.orderService.startScreening(this.id(), v.screeningType!, v.screenedBySystem || undefined)
      .subscribe({
        next: (created) => {
          this.orderService.updateScreening(this.id(), created.id, {
            status: 'Passed',
            resultDetail: 'Auto-screened: No adverse records found',
            reviewedBy: 'System (simulated)',
          }).subscribe({
            next: () => { this.addSaving.set(false); this.addForm.reset({ screeningType: 'OFAC', screenedBySystem: 'LexisNexis' }); this.loadScreenings(); },
            error: () => { this.addSaving.set(false); this.loadScreenings(); },
          });
        },
        error: () => { this.addError.set('Failed to start screening.'); this.addSaving.set(false); },
      });
  }

  submitUpdate(screeningId: number) {
    if (this.updateForm.invalid) return;
    this.saving.set(true);
    this.error.set(null);
    const v = this.updateForm.value;
    this.orderService.updateScreening(this.id(), screeningId, {
      status: v.status!,
      resultDetail: v.resultDetail || undefined,
      reviewNotes: v.reviewNotes || undefined,
      reviewedBy: v.reviewedBy || undefined,
    }).subscribe({
      next: () => { this.saving.set(false); this.updatingId.set(null); this.loadScreenings(); },
      error: () => { this.error.set('Failed to update screening.'); this.saving.set(false); },
    });
  }
}
