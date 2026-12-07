import { HttpErrorResponse } from '@angular/common/http';
import { FormControl, FormGroup } from '@angular/forms';
import { toApiError } from './api-error';
import { applyServerErrors } from './apply-server-errors';

describe('toApiError', () => {
  it('uses the problem details detail, code and field errors', () => {
    const error = new HttpErrorResponse({
      status: 400,
      error: {
        title: 'One or more validation errors occurred.',
        detail: 'Fix the highlighted fields.',
        code: 'validation.failed',
        errors: { key: ['Key must be kebab-case.'] },
      },
    });

    expect(toApiError(error)).toEqual({
      status: 400,
      code: 'validation.failed',
      message: 'Fix the highlighted fields.',
      fieldErrors: { key: ['Key must be kebab-case.'] },
    });
  });

  it('falls back to a friendly message per status when there is no problem body', () => {
    expect(toApiError(new HttpErrorResponse({ status: 0 })).message).toContain('Cannot reach the server');
    expect(toApiError(new HttpErrorResponse({ status: 429 })).message).toContain('Too many attempts');
    expect(toApiError(new HttpErrorResponse({ status: 503 })).message).toContain('Something went wrong');
  });

  it('handles non-HTTP errors', () => {
    expect(toApiError(new Error('boom'))).toEqual({ status: -1, message: 'Something went wrong.', fieldErrors: {} });
  });
});

describe('applyServerErrors', () => {
  it('attaches the first message of each known field as a "server" error', () => {
    const form = new FormGroup({ key: new FormControl('x'), name: new FormControl('y') });

    const applied = applyServerErrors(form, {
      status: 400,
      message: 'invalid',
      fieldErrors: { key: ['bad key', 'second'], unknownField: ['ignored'] },
    });

    expect(applied).toBe(true);
    expect(form.controls.key.getError('server')).toBe('bad key');
    expect(form.controls.key.touched).toBe(true);
    expect(form.controls.name.errors).toBeNull();
  });

  it('returns false when no field matches', () => {
    const form = new FormGroup({ key: new FormControl('x') });

    expect(applyServerErrors(form, { status: 422, message: 'rule', fieldErrors: {} })).toBe(false);
  });
});
