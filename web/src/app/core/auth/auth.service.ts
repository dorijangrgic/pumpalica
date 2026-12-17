import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiService } from '../api/api.service';
import { AuthResponse, LoginRequest, RegisterRequest, UserProfile } from '../api/models';
import { PushService } from '../push/push.service';

interface Session {
  accessToken: string;
  accessTokenExpiresAt: number;
  refreshToken: string;
  refreshTokenExpiresAt: number;
}

const STORAGE_KEY = 'pumpalica.session';
/** Refresh a little before the access token runs out, so a request never leaves with a dying token. */
const EXPIRY_MARGIN_MS = 30_000;

/** Keeps the JWT pair (access 1 h, refresh 4 h), rotates it, and holds the signed-in user's profile. */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);
  private readonly push = inject(PushService);
  private readonly authUrl = `${environment.apiBaseUrl}/api/auth`;

  private readonly session = signal<Session | null>(readSession());
  private refreshing: Promise<boolean> | null = null;

  readonly profile = signal<UserProfile | null>(null);
  readonly isLoggedIn = computed(() => {
    const s = this.session();
    return s !== null && s.refreshTokenExpiresAt > Date.now();
  });

  /** The user's IANA zone: from the profile once loaded, else the browser's. */
  readonly timeZone = computed(() => this.profile()?.timeZone ?? browserTimeZone());

  async login(request: LoginRequest): Promise<void> {
    const response = await firstValueFrom(
      this.http.post<AuthResponse>(`${this.authUrl}/login`, request),
    );
    this.store(response);
    await this.loadProfile();
    void this.push.sync();
  }

  async register(request: Omit<RegisterRequest, 'timeZone'>): Promise<void> {
    const response = await firstValueFrom(
      this.http.post<AuthResponse>(`${this.authUrl}/register`, {
        ...request,
        timeZone: browserTimeZone(),
      }),
    );
    this.store(response);
    await this.loadProfile();
    void this.push.sync();
  }

  async logout(): Promise<void> {
    const refreshToken = this.session()?.refreshToken;
    // While still signed in: this device stops getting this user's pushes.
    await this.push.detach();
    this.clear();
    if (refreshToken) {
      // Best effort: the session is already gone on this device.
      await firstValueFrom(this.http.post(`${this.authUrl}/logout`, { refreshToken })).catch(
        () => undefined,
      );
    }
    await this.router.navigateByUrl('/prijava');
  }

  /** Called when the API says the session is no longer valid. */
  async expire(): Promise<void> {
    this.clear();
    await this.router.navigate(['/prijava'], { queryParams: { povratak: this.router.url } });
  }

  async loadProfile(): Promise<UserProfile | null> {
    if (!this.isLoggedIn()) {
      return null;
    }
    const profile = await this.api.getProfile();
    this.profile.set(profile);
    return profile;
  }

  /** A valid access token, refreshing it first if it is about to expire; null when signed out. */
  async getAccessToken(): Promise<string | null> {
    const s = this.session();
    if (!s) {
      return null;
    }
    if (s.accessTokenExpiresAt - EXPIRY_MARGIN_MS > Date.now()) {
      return s.accessToken;
    }
    return (await this.refresh()) ? this.session()!.accessToken : null;
  }

  /** Rotates the token pair once, however many requests ask for it at the same time. */
  refresh(): Promise<boolean> {
    this.refreshing ??= this.doRefresh().finally(() => (this.refreshing = null));
    return this.refreshing;
  }

  async confirmEmail(token: string): Promise<void> {
    await firstValueFrom(this.http.post(`${this.authUrl}/confirm-email`, { token }));
    if (this.isLoggedIn()) {
      await this.loadProfile();
    }
  }

  resendConfirmation(): Promise<unknown> {
    return firstValueFrom(this.http.post(`${this.authUrl}/resend-confirmation`, {}));
  }

  forgotPassword(email: string): Promise<unknown> {
    return firstValueFrom(this.http.post(`${this.authUrl}/forgot-password`, { email }));
  }

  resetPassword(token: string, newPassword: string): Promise<unknown> {
    return firstValueFrom(this.http.post(`${this.authUrl}/reset-password`, { token, newPassword }));
  }

  private async doRefresh(): Promise<boolean> {
    const s = this.session();
    if (!s || s.refreshTokenExpiresAt <= Date.now()) {
      this.clear();
      return false;
    }
    try {
      const response = await firstValueFrom(
        this.http.post<AuthResponse>(`${this.authUrl}/refresh`, { refreshToken: s.refreshToken }),
      );
      this.store(response);
      return true;
    } catch {
      this.clear();
      return false;
    }
  }

  private store(response: AuthResponse): void {
    const session: Session = {
      accessToken: response.accessToken,
      accessTokenExpiresAt: Date.parse(response.accessTokenExpiresAt),
      refreshToken: response.refreshToken,
      refreshTokenExpiresAt: Date.parse(response.refreshTokenExpiresAt),
    };
    localStorage.setItem(STORAGE_KEY, JSON.stringify(session));
    this.session.set(session);
  }

  private clear(): void {
    localStorage.removeItem(STORAGE_KEY);
    this.session.set(null);
    this.profile.set(null);
  }
}

export function browserTimeZone(): string {
  return Intl.DateTimeFormat().resolvedOptions().timeZone || 'Europe/Zagreb';
}

function readSession(): Session | null {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    return raw ? (JSON.parse(raw) as Session) : null;
  } catch {
    return null;
  }
}
