import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { vi } from 'vitest';

import { AuthStore } from '../../core/auth/auth-store';
import { UserProfile } from '../../core/auth/auth-models';
import { DashboardPage } from './dashboard-page';

describe('DashboardPage', () => {
  const user = signal<UserProfile | null>(null);
  let store: {
    currentUser: typeof user;
    loadCurrentUser: ReturnType<typeof vi.fn>;
    logout: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    user.set(null);
    store = {
      currentUser: user,
      loadCurrentUser: vi.fn(() => Promise.resolve()),
      logout: vi.fn(),
    };
    TestBed.configureTestingModule({
      imports: [DashboardPage],
      providers: [{ provide: AuthStore, useValue: store }],
    });
    await TestBed.compileComponents();
  });

  it('restores the current user on creation', () => {
    TestBed.createComponent(DashboardPage);

    expect(store.loadCurrentUser).toHaveBeenCalledTimes(1);
  });

  it('shows the username once the profile is loaded', async () => {
    const fixture = TestBed.createComponent(DashboardPage);
    await fixture.whenStable();

    user.set({ id: '1', username: 'alex', createdAt: '2026-06-12T09:00:00+00:00' });
    await fixture.whenStable();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('.top-bar-user')?.textContent).toContain('alex');
  });

  it('signs out via the store', async () => {
    const fixture = TestBed.createComponent(DashboardPage);
    await fixture.whenStable();

    (fixture.nativeElement as HTMLElement)
      .querySelector<HTMLButtonElement>('.tf-btn-ghost')!
      .click();

    expect(store.logout).toHaveBeenCalledTimes(1);
  });
});
