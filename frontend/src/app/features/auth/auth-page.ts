import { NgTemplateOutlet } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import {
  AbstractControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';

import { problemDetail, validationErrors } from '../../core/api/api-error';
import { AuthStore } from '../../core/auth/auth-store';

const MIN_PASSWORD_LENGTH = 8;

type AuthField = 'username' | 'password';

/** Group-level check for the register mode's confirm-password field. */
function passwordsMatch(group: AbstractControl): ValidationErrors | null {
  return group.get('password')?.value === group.get('confirm')?.value
    ? null
    : { passwordsMismatch: true };
}

/**
 * Combined sign-in / create-account screen per design/TaskFlow.html. The
 * /login and /register routes both render it; the active route picks the mode
 * and the tabs navigate between the two.
 */
@Component({
  selector: 'app-auth-page',
  imports: [ReactiveFormsModule, RouterLink, NgTemplateOutlet],
  templateUrl: './auth-page.html',
  styleUrl: './auth-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AuthPage {
  private readonly store = inject(AuthStore);
  private readonly router = inject(Router);
  private readonly fb = inject(NonNullableFormBuilder);

  /** Static per instance: each route creates its own component. */
  protected readonly isRegister =
    inject(ActivatedRoute).snapshot.routeConfig?.path === 'register';

  protected readonly form = this.fb.group(
    {
      username: ['', Validators.required],
      // contracts.md: the 8-character minimum applies to registration only.
      password: [
        '',
        this.isRegister
          ? [Validators.required, Validators.minLength(MIN_PASSWORD_LENGTH)]
          : [Validators.required],
      ],
      // Rendered (and checked) in register mode only, per design/TaskFlow.html.
      confirm: [''],
    },
    { validators: this.isRegister ? [passwordsMatch] : null },
  );

  protected readonly submitting = signal(false);
  protected readonly submitted = signal(false);
  /** Generic banner message (failed login, unexpected errors). */
  protected readonly serverError = signal<string | null>(null);
  /** 400 validation errors keyed by camelCase API field name (contracts.md). */
  protected readonly serverFieldErrors = signal<Record<string, string[]>>({});

  protected readonly heading = this.isRegister ? 'Create your account' : 'Welcome back';
  protected readonly subheading = this.isRegister
    ? 'Start organising your work in minutes.'
    : 'Sign in to pick up where you left off.';
  protected readonly cta = this.isRegister ? 'Create account' : 'Sign in';
  protected readonly switchText = this.isRegister
    ? 'Already have an account?'
    : "Don't have an account?";
  protected readonly switchCta = this.isRegister ? 'Sign in' : 'Create one';
  protected readonly switchLink = this.isRegister ? '/login' : '/register';

  /** First applicable message for a field: server-reported, then client-side. */
  protected fieldError(field: AuthField): string | null {
    const serverMessage = this.serverFieldErrors()[field]?.[0];
    if (serverMessage) {
      return serverMessage;
    }
    const control = this.form.controls[field];
    if (!this.submitted() && !control.touched) {
      return null;
    }
    if (control.hasError('required')) {
      return field === 'username' ? 'Username is required.' : 'Password is required.';
    }
    if (control.hasError('minlength')) {
      return `Use at least ${MIN_PASSWORD_LENGTH} characters.`;
    }
    return null;
  }

  /** Mismatch message for the register mode's confirm field. */
  protected confirmError(): string | null {
    const control = this.form.controls.confirm;
    if (!this.submitted() && !control.touched) {
      return null;
    }
    return this.form.hasError('passwordsMismatch') ? 'Passwords do not match.' : null;
  }

  protected async onSubmit(): Promise<void> {
    this.submitted.set(true);
    this.serverError.set(null);
    this.serverFieldErrors.set({});
    if (this.form.invalid) {
      return;
    }

    this.submitting.set(true);
    const { username, password } = this.form.getRawValue();
    try {
      if (this.isRegister) {
        await this.store.register(username, password);
      } else {
        await this.store.login(username, password);
      }
      await this.router.navigateByUrl('/tasks');
    } catch (error) {
      this.applyServerError(error);
    } finally {
      this.submitting.set(false);
    }
  }

  private applyServerError(error: unknown): void {
    const fieldErrors = validationErrors(error);
    if (fieldErrors) {
      this.serverFieldErrors.set(fieldErrors);
      return;
    }
    if (!this.isRegister && error instanceof HttpErrorResponse && error.status === 401) {
      // The API's 401 is deliberately generic (contracts.md); mirror it.
      this.serverError.set('Invalid username or password.');
      return;
    }
    // 409 username taken (and any other detail-carrying failure).
    this.serverError.set(problemDetail(error) ?? 'Something went wrong. Please try again.');
  }
}
