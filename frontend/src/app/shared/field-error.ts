import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { AbstractControl } from '@angular/forms';

const MESSAGES: Record<string, (e: any) => string> = {
  required: () => 'This field is required.',
  email: () => 'Enter a valid email address.',
  minlength: (e) => `Must be at least ${e.requiredLength} characters.`,
  maxlength: (e) => `Must be at most ${e.requiredLength} characters.`,
  min: (e) => `Must be at least ${e.min}.`,
  max: (e) => `Must be at most ${e.max}.`,
  pattern: () => 'Invalid format.',
  isbn: () => 'Enter a valid ISBN-10 or ISBN-13 (check digit is verified).',
  passwordStrength: () => 'Use upper and lower case letters and a digit.',
  server: (e) => e,
};

/** Shows the first validation message of a control once the user has interacted with it. */
@Component({
  selector: 'app-field-error',
  changeDetection: ChangeDetectionStrategy.Default,
  template: `
    @if (message(); as text) {
      <small class="field__error" role="alert">{{ text }}</small>
    }
  `,
})
export class FieldError {
  readonly control = input.required<AbstractControl>();

  protected message(): string | null {
    const c = this.control();
    if (!c.errors || !(c.touched || c.dirty)) return null;
    const [key, value] = Object.entries(c.errors)[0];
    return (MESSAGES[key] ?? (() => 'Invalid value.'))(value);
  }
}
