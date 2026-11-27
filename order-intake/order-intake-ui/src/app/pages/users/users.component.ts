import { Component, signal, inject, OnInit } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';

interface UserSummary {
  publicId: string;
  username: string;
  firstName: string;
  lastName: string;
  email: string;
  roles: string[];
  branchCode?: string;
  isActive: boolean;
  lastLoginAt?: string;
  createdAt: string;
}

function roleBadge(role: string): string {
  if (role === 'Admin') return 'badge-cancelled';
  if (role === 'Manager') return 'badge-approved';
  if (role === 'TitleOfficer') return 'badge-inprogress';
  if (role === 'Underwriter') return 'badge-inprogress';
  if (role === 'Closer') return 'badge-draft';
  return 'badge-draft';
}

function fmtDate(d?: string) {
  if (!d) return 'Never';
  return new Date(d).toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' });
}

@Component({
  selector: 'app-users',
  template: `
  <div style="padding:0 24px 24px">
    <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:20px;padding-top:8px">
      <div>
        <div style="font-size:18px;font-weight:700;color:var(--text-primary)">User Management</div>
        <div style="font-size:13px;color:var(--text-muted);margin-top:2px">NCS TPS system users and roles</div>
      </div>
      <div style="font-size:13px;color:var(--text-muted)">{{ users().length }} users</div>
    </div>

    @if (loading()) {
      <div style="text-align:center;padding:40px;color:var(--text-muted)">Loading users…</div>
    } @else if (error()) {
      <div class="alert alert-danger">{{ error() }}</div>
    } @else {
      <div style="display:grid;gap:12px">
        @for (u of users(); track u.publicId) {
          <div class="card card-sm" style="display:flex;align-items:center;gap:16px;padding:14px 16px">
            <div style="width:40px;height:40px;border-radius:50%;background:var(--primary);color:#fff;display:flex;align-items:center;justify-content:center;font-weight:700;font-size:15px;flex-shrink:0">
              {{ (u.firstName[0] ?? '') + (u.lastName[0] ?? '') }}
            </div>
            <div style="flex:1;min-width:0">
              <div style="font-weight:600;font-size:14px">{{ u.firstName }} {{ u.lastName }}</div>
              <div style="font-size:12px;color:var(--text-muted);margin-top:2px">{{ u.username }} · {{ u.email }}</div>
            </div>
            <div style="display:flex;gap:6px;flex-wrap:wrap;justify-content:flex-end">
              @for (role of u.roles; track role) {
                <span class="badge {{ roleBadgeFn(role) }}" style="font-size:11px">{{ role }}</span>
              }
            </div>
            <div style="text-align:right;min-width:100px">
              <div style="font-size:11px;color:var(--text-muted)">{{ u.branchCode || '—' }}</div>
              <div style="font-size:11px;color:var(--text-muted);margin-top:2px">Last login: {{ fmtDate(u.lastLoginAt) }}</div>
            </div>
            <div>
              <span class="badge {{ u.isActive ? 'badge-approved' : 'badge-cancelled' }}" style="font-size:11px">{{ u.isActive ? 'Active' : 'Inactive' }}</span>
            </div>
          </div>
        }
      </div>

      <div style="margin-top:24px;padding:16px;background:var(--surface-secondary);border-radius:8px;border:1px solid var(--border)">
        <div style="font-size:12px;font-weight:700;color:var(--text-secondary);margin-bottom:10px;text-transform:uppercase;letter-spacing:.04em">Role Permissions</div>
        <div style="display:grid;grid-template-columns:repeat(auto-fill,minmax(200px,1fr));gap:10px;font-size:12px">
          <div><span class="badge badge-cancelled" style="font-size:11px">Admin</span> <span style="color:var(--text-secondary);margin-left:6px">Full system access, user management</span></div>
          <div><span class="badge badge-approved" style="font-size:11px">Manager</span> <span style="color:var(--text-secondary);margin-left:6px">Approve pricing, close files</span></div>
          <div><span class="badge badge-inprogress" style="font-size:11px">TitleOfficer</span> <span style="color:var(--text-secondary);margin-left:6px">Stages 1–9</span></div>
          <div><span class="badge badge-inprogress" style="font-size:11px">Underwriter</span> <span style="color:var(--text-secondary);margin-left:6px">Underwriting approvals</span></div>
          <div><span class="badge badge-draft" style="font-size:11px">Closer</span> <span style="color:var(--text-secondary);margin-left:6px">Closing stages 10–17</span></div>
        </div>
      </div>
    }
  </div>
  `,
})
export class UsersComponent implements OnInit {
  private http = inject(HttpClient);
  private base = '/api';

  users = signal<UserSummary[]>([]);
  loading = signal(true);
  error = signal('');
  roleBadgeFn = roleBadge;
  fmtDate = fmtDate;

  async ngOnInit() {
    try {
      const result = await firstValueFrom(
        this.http.get<UserSummary[]>(`${this.base}/users`)
      );
      this.users.set(result ?? []);
    } catch (e: any) {
      this.error.set(e?.error?.message ?? 'Failed to load users. Admin access required.');
    } finally {
      this.loading.set(false);
    }
  }
}
