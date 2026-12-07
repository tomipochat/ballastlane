import { FormGroup } from '@angular/forms';
import { ApiError } from './api-error';

/**
 * Copies field-level validation errors from the API onto matching form controls
 * (as a `server` error) so they render next to the field the user has to fix.
 * Returns true when at least one error was attached to a control.
 */
export function applyServerErrors(form: FormGroup, error: ApiError): boolean {
  let applied = false;
  for (const [field, messages] of Object.entries(error.fieldErrors)) {
    const control = form.get(field);
    if (control && messages.length > 0) {
      control.setErrors({ ...control.errors, server: messages[0] });
      control.markAsTouched();
      applied = true;
    }
  }
  return applied;
}
