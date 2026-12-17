import { HttpErrorResponse } from '@angular/common/http';
import { ProblemDetails } from '@core/api/models';

/** The API's error code (ProblemDetails `code`), e.g. "week.start_in_past", or null. */
export function errorCode(error: unknown): string | null {
  return problemOf(error)?.code ?? null;
}

/** HTTP status of a failed call, or 0 when there was no response. */
export function errorStatus(error: unknown): number {
  return error instanceof HttpErrorResponse ? error.status : 0;
}

/**
 * A message the user can read. The API already writes its messages in Croatian,
 * so we show them as they are and only cover what has no message.
 */
export function errorMessage(
  error: unknown,
  fallback = 'Nešto je pošlo po zlu. Pokušaj ponovo.',
): string {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 0) {
      return 'Nema veze sa serverom. Provjeri internet i pokušaj ponovo.';
    }
    if (error.status === 429) {
      return 'Previše pokušaja. Pričekaj minutu pa pokušaj ponovo.';
    }

    const problem = problemOf(error);
    const validation = problem?.errors ? Object.values(problem.errors).flat() : [];
    if (validation.length > 0) {
      return validation.join(' ');
    }
    if (problem?.title && error.status < 500) {
      return problem.title;
    }
  }
  return fallback;
}

function problemOf(error: unknown): ProblemDetails | null {
  if (error instanceof HttpErrorResponse && error.error && typeof error.error === 'object') {
    return error.error as ProblemDetails;
  }
  return null;
}
