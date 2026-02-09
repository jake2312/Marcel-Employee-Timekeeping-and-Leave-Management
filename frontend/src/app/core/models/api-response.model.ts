export interface ApiResponse<T> {
  success: boolean;
  message: string;
  data: T;
  errors: string[];
}

export interface PagedPayload<T> {
  items: T[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
}
