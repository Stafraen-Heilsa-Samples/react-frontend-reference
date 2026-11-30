/** Standard error shape from the backend (ProblemDetails). */
export interface ApiError {
  status: number;
  title: string;
  detail?: string;
  traceId?: string;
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
  | { status: 'error'; error: string };
