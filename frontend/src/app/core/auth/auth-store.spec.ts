import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { of, throwError } from 'rxjs';
import { vi } from 'vitest';

import { AuthApi } from './auth-api';
import { UserProfile } from './auth-models';
import { AuthStore } from './auth-store';

const TOKEN_KEY = 'taskflow.token';

const profile: UserProfile = {
  id: 'a4b1d8a0-0000-0000-0000-000000000001',
  username: 'alex',
  createdAt: '2026-06-12T09:00:00+00:00',
};

describe('AuthStore', () => {
  let api: {
    register: ReturnType<typeof vi.fn>;
    login: ReturnType<typeof vi.fn>;
    me: ReturnType<typeof vi.fn>;
  };
  let router: { navigateByUrl: ReturnType<typeof vi.fn> };

  beforeEach(() => {
    localStorage.clear();
    api = {
      register: vi.fn(() => of({ id: profile.id })),
      login: vi.fn(() => of({ token: 'jwt-token' })),
      me: vi.fn(() => of(profile)),
    };
    router = { navigateByUrl: vi.fn(() => Promise.resolve(true)) };
    TestBed.configureTestingModule({
      providers: [
        { provide: AuthApi, useValue: api },
        { provide: Router, useValue: router },
      ],
    });
  });

  afterEach(() => localStorage.clear());

  it('starts unauthenticated when no token is stored', () => {
    const store = TestBed.inject(AuthStore);

    expect(store.isAuthenticated()).toBe(false);
    expect(store.token()).toBeNull();
    expect(store.currentUser()).toBeNull();
  });

  it('restores a persisted token on creation', () => {
    localStorage.setItem(TOKEN_KEY, 'stored-token');

    const store = TestBed.inject(AuthStore);

    expect(store.isAuthenticated()).toBe(true);
    expect(store.token()).toBe('stored-token');
  });

  it('login stores the token, persists it, and loads the current user', async () => {
    const store = TestBed.inject(AuthStore);

    await store.login('alex', 'password1');

    expect(api.login).toHaveBeenCalledWith('alex', 'password1');
    expect(store.token()).toBe('jwt-token');
    expect(localStorage.getItem(TOKEN_KEY)).toBe('jwt-token');
    expect(store.currentUser()).toEqual(profile);
    expect(store.isAuthenticated()).toBe(true);
  });

  it('failed login leaves the session untouched', async () => {
    api.login.mockReturnValue(throwError(() => new Error('401')));
    const store = TestBed.inject(AuthStore);

    await expect(store.login('alex', 'wrong')).rejects.toThrow();

    expect(store.isAuthenticated()).toBe(false);
    expect(localStorage.getItem(TOKEN_KEY)).toBeNull();
  });

  it('register creates the account and then logs in with the same credentials', async () => {
    const store = TestBed.inject(AuthStore);

    await store.register('alex', 'password1');

    expect(api.register).toHaveBeenCalledWith('alex', 'password1');
    expect(api.login).toHaveBeenCalledWith('alex', 'password1');
    expect(store.isAuthenticated()).toBe(true);
    expect(store.currentUser()).toEqual(profile);
  });

  it('failed registration does not attempt a login', async () => {
    api.register.mockReturnValue(throwError(() => new Error('409')));
    const store = TestBed.inject(AuthStore);

    await expect(store.register('alex', 'password1')).rejects.toThrow();

    expect(api.login).not.toHaveBeenCalled();
    expect(store.isAuthenticated()).toBe(false);
  });

  it('loadCurrentUser fetches the profile for a restored token', async () => {
    localStorage.setItem(TOKEN_KEY, 'stored-token');
    const store = TestBed.inject(AuthStore);

    await store.loadCurrentUser();

    expect(api.me).toHaveBeenCalledTimes(1);
    expect(store.currentUser()).toEqual(profile);
  });

  it('loadCurrentUser is a no-op without a token or when already loaded', async () => {
    const store = TestBed.inject(AuthStore);

    await store.loadCurrentUser();
    expect(api.me).not.toHaveBeenCalled();

    await store.login('alex', 'password1');
    api.me.mockClear();
    await store.loadCurrentUser();
    expect(api.me).not.toHaveBeenCalled();
  });

  it('logout clears the session and navigates to /login', async () => {
    const store = TestBed.inject(AuthStore);
    await store.login('alex', 'password1');

    store.logout();

    expect(store.token()).toBeNull();
    expect(store.currentUser()).toBeNull();
    expect(store.isAuthenticated()).toBe(false);
    expect(localStorage.getItem(TOKEN_KEY)).toBeNull();
    expect(router.navigateByUrl).toHaveBeenCalledWith('/login');
  });
});
