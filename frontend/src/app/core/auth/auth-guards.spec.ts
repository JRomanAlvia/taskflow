import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, RouterStateSnapshot, UrlTree, provideRouter } from '@angular/router';

import { authGuard, guestGuard } from './auth-guards';
import { AuthStore } from './auth-store';

describe('auth guards', () => {
  function run(guard: typeof authGuard, authenticated: boolean): boolean | UrlTree {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: AuthStore, useValue: { isAuthenticated: () => authenticated } },
      ],
    });
    return TestBed.runInInjectionContext(() =>
      guard({} as ActivatedRouteSnapshot, {} as RouterStateSnapshot),
    ) as boolean | UrlTree;
  }

  describe('authGuard', () => {
    it('allows an authenticated user through', () => {
      expect(run(authGuard, true)).toBe(true);
    });

    it('sends an anonymous visitor to /login', () => {
      const result = run(authGuard, false);
      expect(result).toBeInstanceOf(UrlTree);
      expect(result.toString()).toBe('/login');
    });
  });

  describe('guestGuard', () => {
    it('allows an anonymous visitor through', () => {
      expect(run(guestGuard, false)).toBe(true);
    });

    it('sends a signed-in user to /tasks', () => {
      const result = run(guestGuard, true);
      expect(result).toBeInstanceOf(UrlTree);
      expect(result.toString()).toBe('/tasks');
    });
  });
});
