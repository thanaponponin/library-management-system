import { AbstractControl, FormGroup, ValidationErrors, ValidatorFn } from '@angular/forms';
import { ApiError } from '../core/api/api-error';

/** Mirrors the server's ISBN-10 / ISBN-13 checksum rule so users get instant feedback. */
export function isValidIsbn(value: string): boolean {
  const s = value.replace(/[^0-9Xx]/g, '').toUpperCase();
  if (s.length === 10) {
    let sum = 0;
    for (let i = 0; i < 10; i++) {
      const ch = s[i];
      if (ch === 'X' && i !== 9) return false;
      sum += (ch === 'X' ? 10 : Number(ch)) * (10 - i);
    }
    return sum % 11 === 0;
  }
  if (s.length === 13 && !s.includes('X')) {
    const sum = [...s.slice(0, 12)].reduce((acc, ch, i) => acc + Number(ch) * (i % 2 === 0 ? 1 : 3), 0);
    return (10 - (sum % 10)) % 10 === Number(s[12]);
  }
  return false;
}

export const isbnValidator: ValidatorFn = (control: AbstractControl): ValidationErrors | null =>
  !control.value || isValidIsbn(String(control.value)) ? null : { isbn: true };

/** For id selects that use 0 as "nothing selected". */
export const selectedIdValidator: ValidatorFn = (control) => (Number(control.value) > 0 ? null : { required: true });

export const passwordStrengthValidator: ValidatorFn = (control) => {
  const v = String(control.value ?? '');
  return !v || (/[A-Z]/.test(v) && /[a-z]/.test(v) && /\d/.test(v)) ? null : { passwordStrength: true };
};

/**
 * Puts server-side field errors (400 problem details) on the matching form controls.
 * Returns true when every error found a control, i.e. nothing else needs to be shown.
 */
export function applyServerErrors(form: FormGroup, error: ApiError): boolean {
  let allMapped = true;
  for (const [field, messages] of Object.entries(error.fieldErrors)) {
    const control = form.get(field);
    if (control) {
      control.setErrors({ server: messages[0] });
      control.markAsTouched();
    } else {
      allMapped = false;
    }
  }
  return error.isValidation && allMapped;
}
