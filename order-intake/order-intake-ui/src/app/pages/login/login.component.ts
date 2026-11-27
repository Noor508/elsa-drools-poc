import { Component, signal, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthService } from '../../core/auth.service';
import { CommonModule } from '@angular/common';

interface DemoCred { label: string; username: string; }

@Component({
  selector: 'app-login',
  imports: [FormsModule, CommonModule],
  template: `
    <div class="login-page">
      <div class="login-card">
        <div class="login-brand">
          <div class="brand-logo">NCS TPS</div>
          <div class="brand-sub">National Commercial Services · Title Production System</div>
        </div>

        @if (error()) {
          <div class="login-error">{{ error() }}</div>
        }

        <div class="form-group" style="margin-bottom:14px">
          <label class="form-label">Username</label>
          <input class="form-control" [ngModel]="username()" (ngModelChange)="username.set($event)" placeholder="username" [disabled]="loading()" (keyup.enter)="doLogin()" />
        </div>
        <div class="form-group" style="margin-bottom:20px">
          <label class="form-label">Password</label>
          <input class="form-control" type="password" [ngModel]="password()" (ngModelChange)="password.set($event)" placeholder="••••••••" [disabled]="loading()" (keyup.enter)="doLogin()" />
        </div>

        <button class="btn btn-primary" style="width:100%;justify-content:center;padding:11px" (click)="doLogin()" [disabled]="loading()">
          @if (loading()) { <span class="spinner" style="width:16px;height:16px;border-width:2px;border-color:#fff3;border-top-color:#fff"></span> }
          {{ loading() ? 'Signing in…' : 'Sign In' }}
        </button>

        <div class="demo-hint">
          <p>Demo Credentials (password: Demo1234!)</p>
          <div class="demo-creds">
            @for (c of demoCreds; track c.username) {
              <button class="demo-cred-btn" (click)="fillCred(c)">{{ c.label }}</button>
            }
          </div>
        </div>
      </div>
    </div>
  `
})
export class LoginComponent {
  private auth = inject(AuthService);
  private router = inject(Router);

  username = signal('');
  password = signal('');
  error = signal('');
  loading = signal(false);

  demoCreds: DemoCred[] = [
    { label: 'admin', username: 'admin' },
    { label: 'manager1', username: 'manager1' },
    { label: 'titleofficer1', username: 'titleofficer1' },
    { label: 'underwriter1', username: 'underwriter1' },
    { label: 'closer1', username: 'closer1' },
  ];

  fillCred(c: DemoCred) {
    this.username.set(c.username);
    this.password.set('Demo1234!');
  }

  doLogin() {
    if (!this.username() || !this.password()) {
      this.error.set('Please enter username and password.');
      return;
    }
    this.loading.set(true);
    this.error.set('');
    this.auth.login({ username: this.username(), password: this.password() }).subscribe({
      next: () => this.router.navigate(['/dashboard']),
      error: (err: HttpErrorResponse) => {
        if (err.status === 0) {
          this.error.set('Cannot connect to the API server. Please ensure the backend is running on port 5001.');
        } else if (err.status === 401) {
          this.error.set('Invalid username or password. Please try again.');
        } else {
          this.error.set(`Login failed (HTTP ${err.status}). Please try again.`);
        }
        this.loading.set(false);
      }
    });
  }
}
