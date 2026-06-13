import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { AuthApi } from './auth-api';
import { UserProfile } from './auth-models';

describe('AuthApi', () => {
  let api: AuthApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    api = TestBed.inject(AuthApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('POSTs credentials to /api/auth/register and returns the new id', () => {
    let response: { id: string } | undefined;
    api.register('alex', 'password1').subscribe((r) => (response = r));

    const req = http.expectOne('/api/auth/register');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ username: 'alex', password: 'password1' });
    req.flush({ id: 'a4b1d8a0-0000-0000-0000-000000000001' }, { status: 201, statusText: 'Created' });

    expect(response).toEqual({ id: 'a4b1d8a0-0000-0000-0000-000000000001' });
  });

  it('POSTs credentials to /api/auth/login and returns the token', () => {
    let response: { token: string } | undefined;
    api.login('alex', 'password1').subscribe((r) => (response = r));

    const req = http.expectOne('/api/auth/login');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ username: 'alex', password: 'password1' });
    req.flush({ token: 'jwt-token' });

    expect(response).toEqual({ token: 'jwt-token' });
  });

  it('GETs /api/auth/me and returns the profile', () => {
    let response: UserProfile | undefined;
    api.me().subscribe((r) => (response = r));

    const req = http.expectOne('/api/auth/me');
    expect(req.request.method).toBe('GET');
    const profile: UserProfile = {
      id: 'a4b1d8a0-0000-0000-0000-000000000001',
      username: 'alex',
      createdAt: '2026-06-12T09:00:00+00:00',
    };
    req.flush(profile);

    expect(response).toEqual(profile);
  });
});
