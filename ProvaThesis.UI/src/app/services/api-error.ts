import { HttpErrorResponse } from '@angular/common/http';
import { TimeoutError } from 'rxjs';

export function apiErrorMessage(error: unknown, fallback: string): Error {
  if (error instanceof TimeoutError) {
    return new Error('Request timed out. Please try again.');
  }

  if (error instanceof HttpErrorResponse) {
    const body = error.error;

    if (typeof body === 'string' && body.trim()) {
      try {
        const parsed = JSON.parse(body) as { message?: string; title?: string };
        if (parsed.message) return new Error(parsed.message);
        if (parsed.title) return new Error(parsed.title);
      } catch {
        return new Error(body);
      }
    }

    if (body && typeof body === 'object') {
      const obj = body as {
        message?: string;
        title?: string;
        errors?: Record<string, string[]>;
      };

      if (obj.message) {
        return new Error(obj.message);
      }

      if (obj.errors) {
        const first = Object.values(obj.errors).flat().find((msg) => !!msg);
        if (first) {
          return new Error(first);
        }
      }

      if (obj.title) {
        return new Error(obj.title);
      }
    }

    if (error.status === 0) {
      return new Error('Cannot reach the API. Is the backend running?');
    }
    if (error.status === 401) {
      return new Error(fallback.includes('sign in') || fallback.includes('account')
        ? 'Invalid email or password.'
        : 'Your session expired. Please sign in again.');
    }
    if (error.status === 409) {
      return new Error('An account with this email already exists.');
    }
    if (error.status >= 500) {
      return new Error('Server error. Please try again.');
    }
  }

  if (error instanceof Error && error.message) {
    return error;
  }

  return new Error(fallback);
}
