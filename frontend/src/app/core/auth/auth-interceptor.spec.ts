import { HttpClient, HttpErrorResponse, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { vi } from 'vitest';

import { authInterceptor } from './auth-interceptor';
import { AuthStore } from './auth-store';

const TOKEN_KEY = 'taskflow.token';

describe('authInterceptor', () => {
  let httpClient: HttpClient;
  let http: HttpTestingController;
  let router: { navigateByUrl: ReturnType<typeof vi.fn> };

  function setup(): void {
    router = { navigateByUrl: vi.fn(() => Promise.resolve(true)) };
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        { provide: Router, useValue: router },
      ],
    });
    httpClient = TestBed.inject(HttpClient);
    http = TestBed.inject(HttpTestingController);
  }

  beforeEach(() => localStorage.clear());
  afterEach(() => {
    http.verify();
    localStorage.clear();
  });

  it('attaches Authorization: Bearer when a token exists', () => {
    localStorage.setItem(TOKEN_KEY, 'jwt-token');
    setup();

    httpClient.get('/api/tasks').subscribe();

    const req = http.expectOne('/api/tasks');
    expect(req.request.headers.get('Authorization')).toBe('Bearer jwt-token');
    req.flush([]);
  });

  it('sends no Authorization header without a token', () => {
    setup();

    httpClient.post('/api/auth/login', {}).subscribe();

    const req = http.expectOne('/api/auth/login');
    expect(req.request.headers.has('Authorization')).toBe(false);
    req.flush({ token: 't' });
  });

  it('clears the session and redirects to /login on a 401 from a protected call', () => {
    localStorage.setItem(TOKEN_KEY, 'stale-token');
    setup();
    const store = TestBed.inject(AuthStore);

    let received: HttpErrorResponse | undefined;
    httpClient.get('/api/tasks').subscribe({ error: (e: HttpErrorResponse) => (received = e) });
    http.expectOne('/api/tasks').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(store.isAuthenticated()).toBe(false);
    expect(localStorage.getItem(TOKEN_KEY)).toBeNull();
    expect(router.navigateByUrl).toHaveBeenCalledWith('/login');
    expect(received?.status).toBe(401);
  });

  it('does not end the session on a 401 from login or register', () => {
    setup();
    const store = TestBed.inject(AuthStore);
    const logout = vi.spyOn(store, 'logout');

    let received: HttpErrorResponse | undefined;
    httpClient
      .post('/api/auth/login', { username: 'alex', password: 'wrong' })
      .subscribe({ error: (e: HttpErrorResponse) => (received = e) });
    http.expectOne('/api/auth/login').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(logout).not.toHaveBeenCalled();
    expect(router.navigateByUrl).not.toHaveBeenCalled();
    expect(received?.status).toBe(401);
  });

  it('ends the session on a 401 from a path that only prefix-matches an auth endpoint', () => {
    localStorage.setItem(TOKEN_KEY, 'stale-token');
    setup();
    const store = TestBed.inject(AuthStore);
    const logout = vi.spyOn(store, 'logout');

    let received: HttpErrorResponse | undefined;
    httpClient
      .get('/api/auth/login-history')
      .subscribe({ error: (e: HttpErrorResponse) => (received = e) });
    http
      .expectOne('/api/auth/login-history')
      .flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(logout).toHaveBeenCalled();
    expect(store.isAuthenticated()).toBe(false);
    expect(localStorage.getItem(TOKEN_KEY)).toBeNull();
    expect(router.navigateByUrl).toHaveBeenCalledWith('/login');
    expect(received?.status).toBe(401);
  });

  it('propagates non-401 errors without touching the session', () => {
    localStorage.setItem(TOKEN_KEY, 'jwt-token');
    setup();
    const store = TestBed.inject(AuthStore);

    let received: HttpErrorResponse | undefined;
    httpClient.get('/api/tasks/missing').subscribe({ error: (e: HttpErrorResponse) => (received = e) });
    http.expectOne('/api/tasks/missing').flush(null, { status: 404, statusText: 'Not Found' });

    expect(store.isAuthenticated()).toBe(true);
    expect(received?.status).toBe(404);
  });
});
