import { HttpErrorResponse } from '@angular/common/http';

/**
 * RFC 7807 ProblemDetails as produced by the Web layer (contracts.md):
 * 400s carry an `errors` dictionary keyed by camelCase API field names;
 * 401/404/409 carry a generic `detail` message.
 */
export interface ProblemDetails {
  title?: string;
  detail?: string;
  status?: number;
  errors?: Record<string, string[]>;
}

/** Extracts the field → messages dictionary from a 400 validation response. */
export function validationErrors(error: unknown): Record<string, string[]> | null {
  if (!(error instanceof HttpErrorResponse) || error.status !== 400) {
    return null;
  }
  const body: unknown = error.error;
  if (body !== null && typeof body === 'object' && 'errors' in body) {
    const errors = (body as ProblemDetails).errors;
    if (errors && typeof errors === 'object') {
      return errors;
    }
  }
  return null;
}

/** Extracts the ProblemDetails `detail` message, if the body carries one. */
export function problemDetail(error: unknown): string | null {
  if (!(error instanceof HttpErrorResponse)) {
    return null;
  }
  const body: unknown = error.error;
  if (body !== null && typeof body === 'object' && 'detail' in body) {
    const detail = (body as ProblemDetails).detail;
    if (typeof detail === 'string' && detail.length > 0) {
      return detail;
    }
  }
  return null;
}
