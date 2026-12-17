import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthStore } from '../../core/auth/auth.store';
import { toApiError } from '../../core/api/api-error';
import { ToastService } from '../../core/ui/toast.service';
import { FieldError } from '../../shared/field-error';
import { applyServerErrors, passwordStrengthValidator } from '../../shared/validators';

@Component({
  selector: 'app-register-page',
  imports: [ReactiveFormsModule, RouterLink, FieldError],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="auth">
      <form class="card auth__card" [formGroup]="form" (ngSubmit)="submit()" novalidate>
        <h1>Create an account</h1>
        <p class="muted">Members can search, borrow and return books.</p>

        @if (error()) {
          <div class="alert alert--error" role="alert">{{ error() }}</div>
        }

        <label class="field">
          <span class="field__label">Full name</span>
          <input class="input" formControlName="fullName" autocomplete="name" />
          <app-field-error [control]="form.controls.fullName" />
        </label>
        <label class="field">
          <span class="field__label">Username</span>
          <input class="input" formControlName="username" autocomplete="username" />
          <app-field-error [control]="form.controls.username" />
        </label>
        <label class="field">
          <span class="field__label">Email</span>
          <input class="input" type="email" formControlName="email" autocomplete="email" />
          <app-field-error [control]="form.controls.email" />
        </label>
        <label class="field">
          <span class="field__label">Password</span>
          <input class="input" type="password" formControlName="password" autocomplete="new-password" />
          <small class="field__hint">At least 8 characters with upper and lower case letters and a digit.</small>
          <app-field-error [control]="form.controls.password" />
        </label>

        <button class="btn btn--block" type="submit" [disabled]="submitting()">
          {{ submitting() ? 'Creating account…' : 'Create account' }}
        </button>
        <p class="auth__switch">Already a member? <a routerLink="/login">Sign in</a></p>
      </form>
    </div>
  `,
})
export class RegisterPage {
  private readonly auth = inject(AuthStore);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);

  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly form = inject(NonNullableFormBuilder).group({
    fullName: ['', [Validators.required, Validators.maxLength(150)]],
    username: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(50), Validators.pattern(/^[a-zA-Z0-9._-]+$/)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(256)]],
    password: ['', [Validators.required, Validators.minLength(8), Validators.maxLength(100), passwordStrengthValidator]],
  });

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.submitting.set(true);
    this.error.set(null);
    this.auth.register(this.form.getRawValue()).subscribe({
      next: (user) => {
        this.toast.success(`Welcome, ${user.fullName}!`);
        void this.router.navigateByUrl('/books');
      },
      error: (e) => {
        const error = toApiError(e);
        if (!applyServerErrors(this.form, error)) this.error.set(error.message);
        this.submitting.set(false);
      },
    });
  }
}
