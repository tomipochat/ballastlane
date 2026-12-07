import { HttpErrorResponse } from '@angular/common/http';

/** RFC 9457 problem details as returned by the API. */
export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  code?: string;
  errors?: Record<string, string[]>;
}

/** A UI-friendly view of any failed HTTP call. */
export interface ApiError {
  status: number;
  code?: string;
  message: string;
  fieldErrors: Record<string, string[]>;
}

const FALLBACK_MESSAGES: Record<number, string> = {
  0: 'Cannot reach the server. Is the API running?',
  401: 'Your session has expired. Please sign in again.',
  403: 'You are not allowed to do that.',
  404: 'The requested item no longer exists.',
  429: 'Too many attempts. Please wait a minute and try again.',
};

export function toApiError(error: unknown): ApiError {
  if (!(error instanceof HttpErrorResponse)) {
    return { status: -1, message: 'Something went wrong.', fieldErrors: {} };
  }

  const problem = isProblemDetails(error.error) ? error.error : undefined;
  return {
    status: error.status,
    code: problem?.code,
    message:
      problem?.detail ??
      problem?.title ??
      FALLBACK_MESSAGES[error.status] ??
      'Something went wrong. Please try again.',
    fieldErrors: problem?.errors ?? {},
  };
}

function isProblemDetails(body: unknown): body is ProblemDetails {
  return typeof body === 'object' && body !== null && ('title' in body || 'detail' in body);
}
