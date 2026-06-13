import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';

import { AuthApi } from './auth-api';
import { UserProfile } from './auth-models';

const TOKEN_STORAGE_KEY = 'taskflow.token';

/**
 * Signal-based auth session state. The JWT is persisted in localStorage so a
 * reload keeps the session; the current user is re-fetched lazily after a
 * reload via loadCurrentUser().
 */
@Injectable({ providedIn: 'root' })
export class AuthStore {
  private readonly api = inject(AuthApi);
  private readonly router = inject(Router);

  private readonly tokenState = signal<string | null>(localStorage.getItem(TOKEN_STORAGE_KEY));
  private readonly currentUserState = signal<UserProfile | null>(null);

  readonly token = this.tokenState.asReadonly();
  readonly currentUser = this.currentUserState.asReadonly();
  readonly isAuthenticated = computed(() => this.tokenState() !== null);

  /** Logs in, persists the token, and resolves the current user profile. */
  async login(username: string, password: string): Promise<void> {
    const { token } = await firstValueFrom(this.api.login(username, password));
    localStorage.setItem(TOKEN_STORAGE_KEY, token);
    this.tokenState.set(token);
    this.currentUserState.set(await firstValueFrom(this.api.me()));
  }

  /** Registers the account, then logs straight in with the same credentials. */
  async register(username: string, password: string): Promise<void> {
    await firstValueFrom(this.api.register(username, password));
    await this.login(username, password);
  }

  /** Fetches the profile for a restored token; no-op when already loaded. */
  async loadCurrentUser(): Promise<void> {
    if (!this.isAuthenticated() || this.currentUserState() !== null) {
      return;
    }
    this.currentUserState.set(await firstValueFrom(this.api.me()));
  }

  /** Clears the session and returns to the login screen. */
  logout(): void {
    localStorage.removeItem(TOKEN_STORAGE_KEY);
    this.tokenState.set(null);
    this.currentUserState.set(null);
    void this.router.navigateByUrl('/login');
  }
}
