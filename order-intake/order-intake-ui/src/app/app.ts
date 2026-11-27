import { Component, inject, computed } from '@angular/core';
import { RouterOutlet, RouterLink, RouterLinkActive, Router, NavigationEnd } from '@angular/router';
import { AuthService } from './core/auth.service';
import { filter } from 'rxjs/operators';
import { toSignal } from '@angular/core/rxjs-interop';

@Component({
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  selector: 'app-root',
  template: `
    @if (isLoginPage()) {
      <router-outlet />
    } @else {
    <div class="app-shell">
      <nav class="sidebar">
        <div class="sidebar-brand">
          <div class="brand-name">NCS TPS</div>
          <div class="brand-sub">Title Production System</div>
        </div>
        <div class="sidebar-nav">
          <div class="nav-section-label">Main</div>
          <a routerLink="/dashboard" routerLinkActive="active" class="nav-item">
            <span class="nav-icon">⊞</span> Dashboard
          </a>
          <a routerLink="/orders" routerLinkActive="active" class="nav-item">
            <span class="nav-icon">≡</span> Orders
          </a>
          <a routerLink="/orders/new" routerLinkActive="active" class="nav-item">
            <span class="nav-icon">+</span> New Order
          </a>
          <div class="nav-section-label">Admin</div>
          <a routerLink="/users" routerLinkActive="active" class="nav-item">
            <span class="nav-icon">◎</span> Users
          </a>
        </div>
        <div class="sidebar-footer">
          @if (user()) {
            <div class="user-info">
              <div class="user-avatar">{{ initials() }}</div>
              <div>
                <div class="user-name">{{ user()!.fullName }}</div>
                <div class="user-role">{{ user()!.roles[0] }}</div>
              </div>
            </div>
            <button class="btn-logout" (click)="logout()">Sign Out</button>
          }
        </div>
      </nav>
      <div class="main-area">
        <header class="app-header">
          <div class="header-left">
            <div class="header-title">National Commercial Services</div>
          </div>
          <div class="header-right">
            @if (user()) {
              <span class="header-user">{{ user()!.email }}</span>
            }
          </div>
        </header>
        <div class="page-content">
          <router-outlet />
        </div>
      </div>
    </div>
    }
  `,
  styles: [`:host { display: block; height: 100vh; }`]
})
export class AppComponent {
  private auth = inject(AuthService);
  private router = inject(Router);

  user = this.auth.user;

  private routerEvents = toSignal(
    this.router.events.pipe(filter(e => e instanceof NavigationEnd))
  );

  isLoginPage = computed(() => {
    this.routerEvents(); // reactively track navigation
    return this.router.url === '/login' || this.router.url.startsWith('/login?');
  });

  initials = computed(() => {
    const u = this.auth.user();
    if (!u) return '';
    return u.fullName.split(' ').map(n => n[0]).join('').substring(0, 2).toUpperCase();
  });

  logout() { this.auth.logout(); }
}

// Keep old export for backward compat
export { AppComponent as App };
