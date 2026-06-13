import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ChangeDetectionStrategy, Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';

import { authInterceptor } from '../../core/auth/auth-interceptor';
import { AuthPage } from './auth-page';

const TOKEN_KEY = 'taskflow.token';

@Component({ template: '', changeDetection: ChangeDetectionStrategy.OnPush })
class BlankPage {}

describe('AuthPage', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          { path: 'login', component: AuthPage },
          { path: 'register', component: AuthPage },
          { path: 'tasks', component: BlankPage },
        ]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    localStorage.clear();
  });

  /** Lets the component's pending promise chain advance one macrotask. */
  const settle = () => new Promise<void>((resolve) => setTimeout(resolve));

  async function open(url: '/login' | '/register'): Promise<{
    harness: RouterTestingHarness;
    element: HTMLElement;
  }> {
    const harness = await RouterTestingHarness.create(url);
    return { harness, element: harness.routeNativeElement as HTMLElement };
  }

  function type(element: HTMLElement, selector: string, value: string): void {
    const input = element.querySelector<HTMLInputElement>(selector);
    expect(input).not.toBeNull();
    input!.value = value;
    input!.dispatchEvent(new Event('input'));
  }

  function submit(element: HTMLElement): void {
    element.querySelector('form')!.dispatchEvent(new Event('submit'));
  }

  function fieldErrors(element: HTMLElement): string[] {
    return Array.from(element.querySelectorAll('.tf-field-error')).map(
      (e) => e.textContent?.trim() ?? '',
    );
  }

  it('shows required errors on an empty submit and calls no API', async () => {
    const { harness, element } = await open('/login');

    submit(element);
    harness.detectChanges();

    expect(fieldErrors(element)).toEqual(['Username is required.', 'Password is required.']);
    http.expectNone('/api/auth/login');
  });

  it('register enforces the 8-character password minimum client-side', async () => {
    const { harness, element } = await open('/register');

    type(element, '#username', 'alex');
    type(element, '#password', 'short07');
    type(element, '#confirm', 'short07');
    submit(element);
    harness.detectChanges();

    expect(fieldErrors(element)).toEqual(['Use at least 8 characters.']);
    http.expectNone('/api/auth/register');
  });

  it('register rejects a confirm password that does not match', async () => {
    const { harness, element } = await open('/register');

    type(element, '#username', 'alex');
    type(element, '#password', 'password1');
    type(element, '#confirm', 'password2');
    submit(element);
    harness.detectChanges();

    expect(fieldErrors(element)).toEqual(['Passwords do not match.']);
    http.expectNone('/api/auth/register');
  });

  it('login renders no confirm-password field', async () => {
    const { element } = await open('/login');

    expect(element.querySelector('#confirm')).toBeNull();
  });

  it('login does not enforce the password minimum (contracts.md: register only)', async () => {
    const { harness, element } = await open('/login');

    type(element, '#username', 'alex');
    type(element, '#password', 'short07');
    submit(element);
    harness.detectChanges();

    const req = http.expectOne('/api/auth/login');
    req.flush(null, { status: 401, statusText: 'Unauthorized' });
    await settle();
    harness.detectChanges();

    expect(element.querySelector('.tf-banner-error')?.textContent).toContain(
      'Invalid username or password.',
    );
  });

  it('disables the submit button while the request is pending', async () => {
    const { harness, element } = await open('/login');

    type(element, '#username', 'alex');
    type(element, '#password', 'password1');
    submit(element);
    harness.detectChanges();

    const button = element.querySelector<HTMLButtonElement>('button[type="submit"]')!;
    expect(button.disabled).toBe(true);

    http.expectOne('/api/auth/login').flush(null, { status: 401, statusText: 'Unauthorized' });
    await settle();
    harness.detectChanges();

    expect(button.disabled).toBe(false);
  });

  it('logs in, stores the token, and navigates to /tasks', async () => {
    const { harness, element } = await open('/login');

    type(element, '#username', 'alex');
    type(element, '#password', 'password1');
    submit(element);

    http.expectOne('/api/auth/login').flush({ token: 'jwt-token' });
    await settle();
    const me = http.expectOne('/api/auth/me');
    expect(me.request.headers.get('Authorization')).toBe('Bearer jwt-token');
    me.flush({ id: '1', username: 'alex', createdAt: '2026-06-12T09:00:00+00:00' });
    await settle();
    harness.detectChanges();

    expect(localStorage.getItem(TOKEN_KEY)).toBe('jwt-token');
    expect(TestBed.inject(Router).url).toBe('/tasks');
  });

  it('registers, logs straight in, and navigates to /tasks', async () => {
    const { harness, element } = await open('/register');

    type(element, '#username', 'alex');
    type(element, '#password', 'password1');
    type(element, '#confirm', 'password1');
    submit(element);

    const register = http.expectOne('/api/auth/register');
    expect(register.request.body).toEqual({ username: 'alex', password: 'password1' });
    register.flush({ id: '1' }, { status: 201, statusText: 'Created' });
    await settle();
    http.expectOne('/api/auth/login').flush({ token: 'jwt-token' });
    await settle();
    http
      .expectOne('/api/auth/me')
      .flush({ id: '1', username: 'alex', createdAt: '2026-06-12T09:00:00+00:00' });
    await settle();
    harness.detectChanges();

    expect(TestBed.inject(Router).url).toBe('/tasks');
  });

  it('maps a 400 errors dictionary onto the matching fields', async () => {
    const { harness, element } = await open('/register');

    type(element, '#username', 'alex');
    type(element, '#password', 'password1');
    type(element, '#confirm', 'password1');
    submit(element);

    http.expectOne('/api/auth/register').flush(
      {
        title: 'One or more validation errors occurred.',
        status: 400,
        errors: { username: ['Username must not be blank.'], password: ['Password must be at least 8 characters.'] },
      },
      { status: 400, statusText: 'Bad Request' },
    );
    await settle();
    harness.detectChanges();

    expect(fieldErrors(element)).toEqual([
      'Username must not be blank.',
      'Password must be at least 8 characters.',
    ]);
  });

  it('shows the 409 detail when the username is taken', async () => {
    const { harness, element } = await open('/register');

    type(element, '#username', 'alex');
    type(element, '#password', 'password1');
    type(element, '#confirm', 'password1');
    submit(element);

    http.expectOne('/api/auth/register').flush(
      { title: 'Conflict', status: 409, detail: 'Username is already taken.' },
      { status: 409, statusText: 'Conflict' },
    );
    await settle();
    harness.detectChanges();

    expect(element.querySelector('.tf-banner-error')?.textContent).toContain(
      'Username is already taken.',
    );
  });

  it('renders in register mode on /register with the matching tab active', async () => {
    const { element } = await open('/register');

    expect(element.querySelector('.form-heading')?.textContent).toContain('Create your account');
    expect(element.querySelector('.tab.active')?.textContent).toContain('Create account');
  });
});
