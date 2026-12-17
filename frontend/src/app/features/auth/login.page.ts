import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthStore } from '../../core/auth/auth.store';
import { toApiError } from '../../core/api/api-error';
import { FieldError } from '../../shared/field-error';

@Component({
  selector: 'app-login-page',
  imports: [ReactiveFormsModule, RouterLink, FieldError],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="auth">
      <form class="card auth__card" [formGroup]="form" (ngSubmit)="submit()" novalidate>
        <h1>Sign in</h1>
        <p class="muted">Welcome back to the City Library.</p>

        @if (reason() === 'expired') {
          <div class="alert alert--info">Your session has expired. Please sign in again.</div>
        }
        @if (error()) {
          <div class="alert alert--error" role="alert">{{ error() }}</div>
        }

        <label class="field">
          <span class="field__label">Username or email</span>
          <input class="input" formControlName="usernameOrEmail" autocomplete="username" />
          <app-field-error [control]="form.controls.usernameOrEmail" />
        </label>

        <label class="field">
          <span class="field__label">Password</span>
          <input class="input" type="password" formControlName="password" autocomplete="current-password" />
          <app-field-error [control]="form.controls.password" />
        </label>

        <button class="btn btn--block" type="submit" [disabled]="submitting()">
          {{ submitting() ? 'Signing in…' : 'Sign in' }}
        </button>

        <p class="auth__switch">No account yet? <a routerLink="/register">Create one</a></p>

        <details class="auth__demo">
          <summary>Demo accounts</summary>
          <ul>
            <li><button type="button" class="link" (click)="fill('librarian', 'Librarian@123')">librarian / Librarian&#64;123</button> (Librarian)</li>
            <li><button type="button" class="link" (click)="fill('member', 'Member@123')">member / Member&#64;123</button> (Member)</li>
          </ul>
        </details>
      </form>
    </div>
  `,
})
export class LoginPage {
  private readonly auth = inject(AuthStore);
  private readonly router = inject(Router);

  readonly returnUrl = input<string>();
  readonly reason = input<string>();

  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly form = inject(NonNullableFormBuilder).group({
    usernameOrEmail: ['', [Validators.required, Validators.maxLength(256)]],
    password: ['', [Validators.required]],
  });

  protected fill(username: string, password: string): void {
    this.form.setValue({ usernameOrEmail: username, password });
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.submitting.set(true);
    this.error.set(null);
    this.auth.login(this.form.getRawValue()).subscribe({
      next: () => void this.router.navigateByUrl(this.returnUrl() || '/books'),
      error: (e) => {
        this.error.set(toApiError(e).message);
        this.submitting.set(false);
      },
    });
  }
}
