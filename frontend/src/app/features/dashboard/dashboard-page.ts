import { ChangeDetectionStrategy, Component, inject } from '@angular/core';

import { AuthStore } from '../../core/auth/auth-store';

/**
 * Placeholder for the tasks dashboard (built in unit 6.2). Carries the
 * design's top bar, restores the profile after a reload, and proves the
 * guard + sign-out flow.
 */
@Component({
  selector: 'app-dashboard-page',
  templateUrl: './dashboard-page.html',
  styleUrl: './dashboard-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DashboardPage {
  protected readonly store = inject(AuthStore);

  constructor() {
    // Restores the profile when the session came from localStorage; a stale
    // token gets a 401 and the interceptor routes back to /login.
    void this.store.loadCurrentUser();
  }

  protected signOut(): void {
    this.store.logout();
  }
}
