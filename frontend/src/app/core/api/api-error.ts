import { HttpErrorResponse } from '@angular/common/http';

/** RFC 9457 problem details as produced by the API's global exception handler. */
interface ProblemDetails {
  title?: string;
  detail?: string;
  status?: number;
  code?: string;
  errors?: Record<string, string[]>;
}

/** Normalized error every component receives, whatever went wrong on the wire. */
export class ApiError extends Error {
  constructor(
    readonly status: number,
    message: string,
    readonly code: string,
    readonly fieldErrors: Record<string, string[]> = {},
  ) {
    super(message);
  }

  static from(response: HttpErrorResponse): ApiError {
    if (response.status === 0) {
      return new ApiError(0, 'Cannot reach the server. Check your connection and try again.', 'network_error');
    }
    const body = (typeof response.error === 'object' ? response.error : null) as ProblemDetails | null;
    const message =
      body?.detail ??
      body?.title ??
      (response.status === 429 ? 'Too many attempts. Please wait a minute and try again.' : response.message);
    return new ApiError(response.status, message, body?.code ?? `http_${response.status}`, body?.errors ?? {});
  }

  get isValidation(): boolean {
    return this.status === 400 && Object.keys(this.fieldErrors).length > 0;
  }
}

export function toApiError(error: unknown): ApiError {
  if (error instanceof ApiError) return error;
  if (error instanceof HttpErrorResponse) return ApiError.from(error);
  return new ApiError(-1, error instanceof Error ? error.message : 'Unexpected error', 'client_error');
}
