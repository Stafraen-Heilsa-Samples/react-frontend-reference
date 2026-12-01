/** Standard error shape from the backend (ProblemDetails). */
export interface ApiError {
  status: number;
  title: string;
  detail?: string | undefined;
  traceId?: string | undefined;
}

/** Error thrown by the API client. Carries the ProblemDetails fields from the backend. */
export class ApiRequestError extends Error implements ApiError {
  readonly status: number;
  readonly title: string;
  readonly detail: string | undefined;
  readonly traceId: string | undefined;

  constructor({ status, title, detail, traceId }: ApiError) {
    super(detail ?? title);
    this.name = 'ApiRequestError';
    this.status = status;
    this.title = title;
    this.detail = detail;
    this.traceId = traceId;
  }
}

/** Paginated response wrapper. */
export interface PaginatedResponse<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}

/** Discriminated union for async state. */
export type QueryState<T> =
  | { status: 'idle' }
  | { status: 'loading' }
  | { status: 'success'; data: T }
  | { status: 'error'; error: string; httpStatus?: number };
