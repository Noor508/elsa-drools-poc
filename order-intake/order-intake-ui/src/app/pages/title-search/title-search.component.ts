import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { OrderService } from '../../services/order.service';
import { TitleSearch } from '../../models/order.model';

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
  .hint { color: #666; font-size: 13px; margin: -6px 0 16px; line-height: 1.6; }
  .hint code { background: #f5f5f5; padding: 1px 6px; border-radius: 4px; font-size: 12px; }
  .search-item { padding: 12px 0; border-bottom: 1px solid #f0f0f0; }
  .search-item:last-child { border-bottom: none; }
  .search-top { display: flex; justify-content: space-between; align-items: center; }
  .search-type { font-weight: 600; font-size: 14px; }
  .search-meta { font-size: 12px; color: #888; margin-left: 10px; }
  .search-right { display: flex; gap: 8px; align-items: center; }
  .search-notes { font-size: 13px; color: #666; margin-top: 4px; }
  .search-docs { font-size: 12px; color: #888; margin-top: 4px; }
  .badge { padding: 2px 8px; border-radius: 10px; font-size: 11px; font-weight: 600; }
  .badge-pending { background: #fff3e0; color: #e65100; }
  .badge-passed, .badge-complete { background: #e6f4ea; color: #137333; }
  .badge-failed { background: #fce8e6; color: #c5221f; }
  .badge-manualreview { background: #fef7e0; color: #b06000; }
  .badge-inprogress { background: #e8f0fe; color: #1a73e8; }
  .badge-ordered { background: #f3e8fd; color: #6a1b9a; }
  .badge-received { background: #e8f5e9; color: #2e7d32; }
  .btn-action { background: #1a73e8; color: white; border: none; border-radius: 4px; padding: 4px 10px; font-size: 12px; cursor: pointer; }
  .inline-form { background: #f8f9fc; border-radius: 6px; padding: 12px; margin-top: 10px; }
  .inline-fields { display: grid; grid-template-columns: 1fr 1fr; gap: 12px; margin-bottom: 12px; }
  .form-row { display: grid; grid-template-columns: 1fr 1fr; gap: 16px; margin-bottom: 16px; }
  .field { display: flex; flex-direction: column; gap: 5px; }
  .field label { font-size: 12px; font-weight: 600; color: #555; }
  .field input, .field select { padding: 8px 10px; border: 1px solid #ddd; border-radius: 5px; font-size: 13px; outline: none; }
  .field input:focus, .field select:focus { border-color: #1a73e8; }
  .inline-actions, .actions { display: flex; gap: 8px; justify-content: flex-end; }
  .btn-primary { background: #1a73e8; color: white; border: none; border-radius: 5px; padding: 8px 18px; font-size: 13px; font-weight: 500; cursor: pointer; }
  .btn-primary:disabled { opacity: 0.6; cursor: not-allowed; }
  .btn-ghost { background: transparent; border: 1px solid #ddd; color: #666; border-radius: 5px; padding: 8px 14px; font-size: 13px; cursor: pointer; }
  .error-msg { background: #fce8e6; color: #c5221f; padding: 8px 12px; border-radius: 5px; font-size: 13px; margin-bottom: 8px; }
`;

@Component({
  selector: 'app-title-search',
  standalone: true,
  imports: [CommonModule, RouterLink, ReactiveFormsModule],
  template: `
    <div class="stage-page">
      <div class="breadcrumb">
        <a [routerLink]="['/orders', id()]">← Back to Order {{ orderNumber() }}</a>
      </div>

      <div class="stage-header">
        <div>
          <div class="stage-badge">NCS Step 5 of 18</div>
          <h1>Title Search</h1>
          <p class="stage-desc">
            The title plant is searched for all instruments affecting the property — deeds, mortgages,
            liens, judgments, easements, and encumbrances — going back the required search period.
          </p>
        </div>
        <div class="nav-buttons">
          <a [routerLink]="['/orders', id(), 'screening']" class="btn-prev">← Screening</a>
          <a [routerLink]="['/orders', id(), 'examination']" class="btn-next">Next: Examination →</a>
        </div>
      </div>

      <!-- Existing searches -->
      @if (searches().length > 0) {
        <div class="card">
          <h2>Title Searches ({{ searches().length }})</h2>
          @for (s of searches(); track s.id) {
            <div class="search-item">
              <div class="search-top">
                <div>
                  <span class="search-type">{{ s.searchType }}</span>
                  @if (s.searchProvider) { <span class="search-meta">via {{ s.searchProvider }}</span> }
                  @if (s.searchReferenceNumber) { <span class="search-meta">#{{ s.searchReferenceNumber }}</span> }
                </div>
                <div class="search-right">
                  <span class="badge badge-{{ s.status.toLowerCase() }}">{{ s.status }}</span>
                  @if (s.status !== 'Complete') {
                    <button class="btn-action" (click)="openStatusUpdate(s)">Update Status</button>
                  }
                </div>
              </div>
              @if (s.notes) { <div class="search-notes">{{ s.notes }}</div> }
              @if (s.documentCount > 0) {
                <div class="search-docs">{{ s.documentCount }} instrument(s) recorded</div>
              }
              @if (updatingId() === s.id) {
                <form [formGroup]="updateForm" (ngSubmit)="submitUpdate(s.id)" class="inline-form">
                  <div class="inline-fields">
                    <div class="field">
                      <label>Status</label>
                      <select formControlName="status">
                        <option value="InProgress">In Progress</option>
                        <option value="Received">Received</option>
                        <option value="Complete">Complete</option>
                      </select>
                    </div>
                    <div class="field">
                      <label>Notes</label>
                      <input type="text" formControlName="notes" placeholder="e.g. 30-year search complete" />
                    </div>
                  </div>
                  @if (error()) { <div class="error-msg">{{ error() }}</div> }
                  <div class="inline-actions">
                    <button type="button" class="btn-ghost" (click)="updatingId.set(null)">Cancel</button>
                    <button type="submit" class="btn-primary" [disabled]="saving()">
                      {{ saving() ? 'Saving…' : 'Update' }}
                    </button>
                  </div>
                </form>
              }
            </div>
          }
        </div>
      }

      <!-- Order new search -->
      <div class="card">
        <h2>Order Title Search</h2>
        <form [formGroup]="addForm" (ngSubmit)="submitAdd()">
          <div class="form-row">
            <div class="field">
              <label>Search Type *</label>
              <select formControlName="searchType">
                <option value="FullTitle">Full Title Search (30-year)</option>
                <option value="BringDown">Bring-Down Search</option>
                <option value="UCC">UCC Search</option>
                <option value="Tax">Tax Search</option>
                <option value="Judgment">Judgment Search</option>
              </select>
            </div>
            <div class="field">
              <label>Search Provider</label>
              <input type="text" formControlName="searchProvider" placeholder="e.g. Stewart Title, First American" />
            </div>
          </div>
          <div class="form-row">
            <div class="field">
              <label>Reference Number</label>
              <input type="text" formControlName="searchReferenceNumber" placeholder="e.g. STW-2026-001" />
            </div>
            <div class="field">
              <label>Notes</label>
              <input type="text" formControlName="notes" placeholder="e.g. 30-year full search requested" />
            </div>
          </div>
          @if (addError()) { <div class="error-msg">{{ addError() }}</div> }
          <div class="actions">
            <button type="submit" class="btn-primary" [disabled]="addSaving()">
              {{ addSaving() ? 'Ordering…' : 'Order Title Search' }}
            </button>
          </div>
        </form>
      </div>
    </div>
  `,
  styles: [STAGE_STYLES],
})
export class TitleSearchComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private orderService = inject(OrderService);
  private fb = inject(FormBuilder);

  id = signal('');
  orderNumber = signal('');
  searches = signal<TitleSearch[]>([]);
  saving = signal(false);
  error = signal<string | null>(null);
  addSaving = signal(false);
  addError = signal<string | null>(null);
  updatingId = signal<number | null>(null);

  addForm = this.fb.group({
    searchType: ['FullTitle', Validators.required],
    searchProvider: ['Stewart Title'],
    searchReferenceNumber: [''],
    notes: [''],
  });

  updateForm = this.fb.group({
    status: ['Complete', Validators.required],
    notes: [''],
  });

  ngOnInit() {
    const id = this.route.snapshot.paramMap.get('id')!;
    this.id.set(id);
    this.orderService.getOrder(id).subscribe(o => this.orderNumber.set(o.orderNumber));
    this.loadSearches();
  }

  loadSearches() {
    this.orderService.getTitleSearches(this.id()).subscribe(s => this.searches.set(s));
  }

  openStatusUpdate(s: TitleSearch) {
    this.updatingId.set(s.id);
    this.updateForm.reset({ status: 'Complete', notes: '' });
    this.error.set(null);
  }

  submitAdd() {
    if (this.addForm.invalid) return;
    this.addSaving.set(true);
    this.addError.set(null);
    const v = this.addForm.value;
    this.orderService.createTitleSearch(this.id(), {
      searchType: v.searchType!,
      searchProvider: v.searchProvider || undefined,
      searchReferenceNumber: v.searchReferenceNumber || undefined,
      notes: v.notes || undefined,
    }).subscribe({
      next: () => { this.addSaving.set(false); this.addForm.reset({ searchType: 'FullTitle', searchProvider: '' }); this.loadSearches(); },
      error: () => { this.addError.set('Failed to create title search.'); this.addSaving.set(false); },
    });
  }

  submitUpdate(searchId: number) {
    if (this.updateForm.invalid) return;
    this.saving.set(true);
    this.error.set(null);
    const v = this.updateForm.value;
    this.orderService.updateTitleSearchStatus(this.id(), searchId, v.status!, v.notes || undefined)
      .subscribe({
        next: () => { this.saving.set(false); this.updatingId.set(null); this.loadSearches(); },
        error: () => { this.error.set('Failed to update status.'); this.saving.set(false); },
      });
  }
}
