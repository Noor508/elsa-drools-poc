import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { OrderService } from '../../services/order.service';
import { TitleExamination } from '../../models/order.model';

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
  .exam-header-row { display: flex; align-items: center; gap: 12px; border-bottom: 1px solid #eee; padding-bottom: 10px; margin-bottom: 14px; }
  .exam-header-row h2 { margin: 0; border: none; padding: 0; }
  .hint { color: #666; font-size: 13px; margin: -6px 0 16px; line-height: 1.6; }
  .hint code { background: #f5f5f5; padding: 1px 6px; border-radius: 4px; font-size: 12px; }
  .detail-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 10px; margin-bottom: 16px; }
  .detail-item { display: flex; flex-direction: column; gap: 2px; }
  .detail-item.full { grid-column: span 2; }
  .lbl { font-size: 11px; font-weight: 600; color: #888; text-transform: uppercase; }
  .findings-title { font-size: 14px; font-weight: 600; color: #555; margin: 16px 0 10px; }
  .stage-table { width: 100%; border-collapse: collapse; font-size: 13px; }
  .stage-table th { text-align: left; padding: 8px 10px; background: #f8f9fa; color: #666; font-weight: 600; }
  .stage-table td { padding: 10px; border-top: 1px solid #f0f0f0; }
  .badge { padding: 2px 8px; border-radius: 10px; font-size: 11px; font-weight: 600; }
  .badge-inprogress { background: #e8f0fe; color: #1a73e8; }
  .badge-complete { background: #e6f4ea; color: #137333; }
  .badge-requiresunderwriting { background: #fff3e0; color: #e65100; }
  .badge-open { background: #fce8e6; color: #c5221f; }
  .badge-resolved { background: #e6f4ea; color: #137333; }
  .priority-requirestocure { background: #fce8e6; color: #c5221f; }
  .priority-schedulebii { background: #e8f0fe; color: #1a73e8; }
  .priority-informational { background: #f5f5f5; color: #666; }
  .form-row { display: grid; grid-template-columns: 1fr 1fr; gap: 16px; margin-bottom: 16px; }
  .field { display: flex; flex-direction: column; gap: 5px; }
  .field label { font-size: 12px; font-weight: 600; color: #555; }
  .field input, .field select, .field textarea { padding: 8px 10px; border: 1px solid #ddd; border-radius: 5px; font-size: 13px; outline: none; }
  .field input:focus, .field select:focus, .field textarea:focus { border-color: #1a73e8; }
  .actions { display: flex; gap: 8px; justify-content: flex-end; }
  .btn-primary { background: #1a73e8; color: white; border: none; border-radius: 5px; padding: 8px 18px; font-size: 13px; font-weight: 500; cursor: pointer; }
  .btn-primary:disabled { opacity: 0.6; cursor: not-allowed; }
  .btn-ghost { background: transparent; border: 1px solid #ddd; color: #666; border-radius: 5px; padding: 8px 14px; font-size: 13px; cursor: pointer; }
  .error-msg { background: #fce8e6; color: #c5221f; padding: 8px 12px; border-radius: 5px; font-size: 13px; margin-bottom: 8px; }
  .empty-msg { color: #888; font-size: 13px; padding: 12px 0; }
`;

@Component({
  selector: 'app-examination',
  standalone: true,
  imports: [CommonModule, RouterLink, ReactiveFormsModule],
  template: `
    <div class="stage-page">
      <div class="breadcrumb">
        <a [routerLink]="['/orders', id()]">← Back to Order {{ orderNumber() }}</a>
      </div>

      <div class="stage-header">
        <div>
          <div class="stage-badge">NCS Step 6 of 18</div>
          <h1>Title Examination</h1>
          <p class="stage-desc">
            The title examiner reviews all search results, establishes vesting, identifies encumbrances,
            and records findings (requirements to cure and exceptions to coverage).
          </p>
        </div>
        <div class="nav-buttons">
          <a [routerLink]="['/orders', id(), 'title-search']" class="btn-prev">← Title Search</a>
          <a [routerLink]="['/orders', id(), 'commitment']" class="btn-next">Next: Commitment →</a>
        </div>
      </div>

      <!-- Examination details (if started) -->
      @if (exam()) {
        <div class="card">
          <div class="exam-header-row">
            <h2>Examination</h2>
            <span class="badge badge-{{ exam()!.status.toLowerCase() }}">{{ exam()!.status }}</span>
          </div>
          <div class="detail-grid">
            @if (exam()!.examinerName) {
              <div class="detail-item"><span class="lbl">Examiner</span><span>{{ exam()!.examinerName }}</span></div>
            }
            @if (exam()!.vestingStatement) {
              <div class="detail-item"><span class="lbl">Vesting</span><span>{{ exam()!.vestingStatement }}</span></div>
            }
            @if (exam()!.examinationOpinion) {
              <div class="detail-item full"><span class="lbl">Opinion</span><span>{{ exam()!.examinationOpinion }}</span></div>
            }
          </div>

          <h3 class="findings-title">
            Findings ({{ exam()!.openFindings }} open / {{ exam()!.findingCount }} total)
          </h3>
          @if (exam()!.findings.length > 0) {
            <table class="stage-table">
              <thead>
                <tr><th>Type</th><th>Priority</th><th>Status</th><th>Description</th><th>Holder</th><th>Amount</th></tr>
              </thead>
              <tbody>
                @for (f of exam()!.findings; track f.id) {
                  <tr>
                    <td>{{ f.findingType }}</td>
                    <td><span class="badge priority-{{ f.priority.toLowerCase() }}">{{ f.priority }}</span></td>
                    <td><span class="badge badge-{{ f.status.toLowerCase() }}">{{ f.status }}</span></td>
                    <td>{{ f.description }}</td>
                    <td>{{ f.holderName || '—' }}</td>
                    <td>{{ f.amount ? (f.amount | currency) : '—' }}</td>
                  </tr>
                }
              </tbody>
            </table>
          } @else {
            <p class="empty-msg">No findings recorded yet. Add a finding below.</p>
          }
        </div>

        <!-- Add Finding -->
        <div class="card">
          <h2>Add Finding</h2>
          <p style="color:#666;font-size:13px;margin:-6px 0 16px">
            Schedule B-I = must be cured before closing. Schedule B-II = permanent exception included in the issued policy (amount = payoff balance for liens; leave blank for easements).
          </p>
          <form [formGroup]="findingForm" (ngSubmit)="submitFinding()">
            <div class="form-row">
              <div class="field">
                <label>Finding Type *</label>
                <select formControlName="findingType">
                  <option value="MortgageLien">Mortgage Lien</option>
                  <option value="TaxLien">Tax Lien</option>
                  <option value="MechanicsLien">Mechanics Lien</option>
                  <option value="JudgmentLien">Judgment Lien</option>
                  <option value="Easement">Easement</option>
                  <option value="CovenantRestriction">Covenant / Restriction</option>
                  <option value="BoundaryIssue">Boundary Issue</option>
                  <option value="OwnershipGap">Ownership Gap</option>
                  <option value="UCC">UCC Filing</option>
                  <option value="Other">Other</option>
                </select>
              </div>
              <div class="field">
                <label>Priority *</label>
                <select formControlName="priority">
                  <option value="RequiresToCure">Requires to Cure (Schedule B-I)</option>
                  <option value="ScheduleBII">Schedule B-II Exception</option>
                  <option value="Informational">Informational Only</option>
                </select>
              </div>
            </div>
            <div class="field" style="margin-bottom:14px">
              <label>Description *</label>
              <textarea formControlName="description" rows="2" placeholder="Describe the finding…"></textarea>
            </div>
            <div class="form-row">
              <div class="field">
                <label>Holder / Creditor Name</label>
                <input type="text" formControlName="holderName" placeholder="e.g. Wells Fargo Bank" />
              </div>
              <div class="field">
                <label>Amount</label>
                <input type="number" formControlName="amount" placeholder="0.00" />
              </div>
            </div>
            @if (findingError()) { <div class="error-msg">{{ findingError() }}</div> }
            <div class="actions">
              <button type="submit" class="btn-primary" [disabled]="findingSaving()">
                {{ findingSaving() ? 'Adding…' : 'Add Finding' }}
              </button>
            </div>
          </form>
        </div>

      } @else {
        <!-- Start Examination -->
        <div class="card">
          <h2>Start Title Examination</h2>
          <form [formGroup]="examForm" (ngSubmit)="submitExam()">
            <div class="form-row">
              <div class="field">
                <label>Examiner Name</label>
                <input type="text" formControlName="examinerName" placeholder="e.g. Faisal Mehmood" />
              </div>
              <div class="field">
                <label>Vesting Statement</label>
                <input type="text" formControlName="vestingStatement" placeholder="e.g. John Smith, a single man" />
              </div>
            </div>
            <div class="field" style="margin-bottom:14px">
              <label>Examination Opinion</label>
              <textarea formControlName="examinationOpinion" rows="2" placeholder="e.g. Title is marketable and insurable…"></textarea>
            </div>
            <div class="field" style="margin-bottom:14px">
              <label>Notes</label>
              <textarea formControlName="notes" rows="2" placeholder="Additional notes…"></textarea>
            </div>
            @if (examError()) { <div class="error-msg">{{ examError() }}</div> }
            <div class="actions">
              <button type="submit" class="btn-primary" [disabled]="examSaving()">
                {{ examSaving() ? 'Starting…' : 'Start Examination' }}
              </button>
            </div>
          </form>
        </div>
      }
    </div>
  `,
  styles: [STAGE_STYLES],
})
export class ExaminationComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private orderService = inject(OrderService);
  private fb = inject(FormBuilder);

  id = signal('');
  orderNumber = signal('');
  exam = signal<TitleExamination | null>(null);
  examSaving = signal(false);
  examError = signal<string | null>(null);
  findingSaving = signal(false);
  findingError = signal<string | null>(null);

  examForm = this.fb.group({
    examinerName: [''],
    vestingStatement: [''],
    examinationOpinion: [''],
    notes: [''],
  });

  findingForm = this.fb.group({
    findingType: ['Easement', Validators.required],
    priority: ['ScheduleBII', Validators.required],
    description: ['', Validators.required],
    holderName: [''],
    amount: [null as number | null],
  });

  ngOnInit() {
    const id = this.route.snapshot.paramMap.get('id')!;
    this.id.set(id);
    this.orderService.getOrder(id).subscribe(o => this.orderNumber.set(o.orderNumber));
    this.loadExam();
  }

  loadExam() {
    this.orderService.getExamination(this.id()).subscribe({
      next: e => this.exam.set(e),
      error: () => this.exam.set(null),
    });
  }

  submitExam() {
    this.examSaving.set(true);
    this.examError.set(null);
    const v = this.examForm.value;
    this.orderService.createExamination(this.id(), {
      examinerName: v.examinerName || undefined,
      vestingStatement: v.vestingStatement || undefined,
      examinationOpinion: v.examinationOpinion || undefined,
      notes: v.notes || undefined,
    }).subscribe({
      next: () => { this.examSaving.set(false); this.loadExam(); },
      error: () => { this.examError.set('Failed to start examination.'); this.examSaving.set(false); },
    });
  }

  submitFinding() {
    if (this.findingForm.invalid) return;
    this.findingSaving.set(true);
    this.findingError.set(null);
    const v = this.findingForm.value;
    this.orderService.addFinding(this.id(), {
      findingType: v.findingType!,
      priority: v.priority!,
      description: v.description!,
      holderName: v.holderName || undefined,
      amount: v.amount || undefined,
    }).subscribe({
      next: () => {
        this.findingSaving.set(false);
        this.findingForm.reset({ findingType: 'Easement', priority: 'ScheduleBII', description: '' });
        this.loadExam();
      },
      error: () => { this.findingError.set('Failed to add finding.'); this.findingSaving.set(false); },
    });
  }
}
