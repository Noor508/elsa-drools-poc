import { Injectable, signal, computed } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { tap, catchError } from 'rxjs/operators';
import { Observable, throwError } from 'rxjs';

export interface LoginRequest { username: string; password: string; }

// Matches the backend TokenResponse record exactly (camelCase from System.Text.Json)
export interface TokenResponse {
  accessToken: string;
  refreshToken: string;
  refreshTokenExpiresAt: string;  // DateTime serialised as ISO string
  userId: string;
  username: string;
  fullName: string;
  roles: string[];
}

// Matches the backend UserProfileResponse record
export interface UserProfile {
  publicId: string;
  username: string;
  firstName: string;
  lastName: string;
  fullName: string;   // computed below after fetch
  email: string;
  phone?: string;
  roles: string[];
  branchCode?: string;
  branch?: string;    // alias for branchCode
}

const ACCESS_KEY = 'ncs_access';
const REFRESH_KEY = 'ncs_refresh';
const USER_KEY = 'ncs_user';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private _user = signal<UserProfile | null>(null);
  readonly user = this._user.asReadonly();
  readonly isAuthenticated = computed(() => this._user() !== null);

  constructor(private http: HttpClient, private router: Router) {
    const saved = localStorage.getItem(USER_KEY);
    if (saved) this._user.set(JSON.parse(saved));
  }

  login(req: LoginRequest): Observable<TokenResponse> {
    return this.http.post<TokenResponse>('/api/auth/login', req).pipe(
      tap(r => {
        localStorage.setItem(ACCESS_KEY, r.accessToken);
        localStorage.setItem(REFRESH_KEY, r.refreshToken);
        // Build profile immediately from the login response (no second round-trip needed)
        const profile: UserProfile = {
          publicId: r.userId,
          username: r.username,
          firstName: r.fullName.split(' ')[0] ?? r.username,
          lastName: r.fullName.split(' ').slice(1).join(' ') ?? '',
          fullName: r.fullName,
          email: r.username + '@ncs.stewart.com',
          roles: r.roles,
        };
        this._user.set(profile);
        localStorage.setItem(USER_KEY, JSON.stringify(profile));
      })
    );
  }

  loadProfile(): void {
    this.http.get<any>('/api/auth/me').pipe(
      catchError(() => throwError(() => new Error('profile load failed')))
    ).subscribe((raw: any) => {
      // Backend returns firstName + lastName separately; normalise to fullName
      const u: UserProfile = {
        publicId: raw.publicId,
        username: raw.username,
        firstName: raw.firstName,
        lastName: raw.lastName,
        fullName: `${raw.firstName} ${raw.lastName}`.trim(),
        email: raw.email,
        phone: raw.phone,
        roles: raw.roles,
        branchCode: raw.branchCode,
        branch: raw.branchCode,
      };
      this._user.set(u);
      localStorage.setItem(USER_KEY, JSON.stringify(u));
    });
  }

  refresh(): Observable<TokenResponse> {
    const refreshToken = localStorage.getItem(REFRESH_KEY) ?? '';
    return this.http.post<TokenResponse>('/api/auth/refresh', { refreshToken }).pipe(
      tap(r => {
        localStorage.setItem(ACCESS_KEY, r.accessToken);
        localStorage.setItem(REFRESH_KEY, r.refreshToken);
      })
    );
  }

  logout(): void {
    this.http.post('/api/auth/logout', {}).pipe(catchError(() => throwError(() => null))).subscribe({
      complete: () => this.clearSession(),
      error: () => this.clearSession()
    });
  }

  clearSession(): void {
    localStorage.removeItem(ACCESS_KEY);
    localStorage.removeItem(REFRESH_KEY);
    localStorage.removeItem(USER_KEY);
    this._user.set(null);
    this.router.navigate(['/login']);
  }

  getAccessToken(): string | null { return localStorage.getItem(ACCESS_KEY); }
  getRefreshToken(): string | null { return localStorage.getItem(REFRESH_KEY); }

  hasRole(role: string): boolean {
    const u = this._user();
    return u ? u.roles.includes(role) : false;
  }
}
