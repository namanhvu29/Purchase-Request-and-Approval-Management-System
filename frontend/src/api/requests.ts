import { apiFetch } from './client'

// Kiểu dữ liệu theo docs/api-contract.md và backend/PurchaseRequests.Api/Requests/RequestEndpoints.cs.

/** Trạng thái backend đang có (enum RequestStatus). Các trạng thái sau báo giá chưa có API. */
export const REQUEST_STATUSES = [
  'Draft',
  'Submitted',
  'Returned',
  'NeedApproved',
  'Rejected',
  'QuoteApproved',
] as const

export type RequestStatus = (typeof REQUEST_STATUSES)[number]

export function isRequestStatus(value: string): value is RequestStatus {
  return (REQUEST_STATUSES as readonly string[]).includes(value)
}

/** Nhãn tiếng Anh hiển thị trên giao diện. */
export const STATUS_LABELS: Record<RequestStatus, string> = {
  Draft: 'Draft',
  Submitted: 'Submitted',
  Returned: 'Returned',
  NeedApproved: 'Need approved',
  Rejected: 'Rejected',
  QuoteApproved: 'Quotation approved',
}

export interface RequestSummary {
  id: string
  requesterId: string
  reason: string
  status: string
  version: number
  createdAtUtc: string
  updatedAtUtc: string
}

export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
}

export interface ListRequestsParams {
  page: number
  pageSize: number
  status?: RequestStatus
}

export function listRequests(
  { page, pageSize, status }: ListRequestsParams,
  signal?: AbortSignal,
): Promise<PagedResult<RequestSummary>> {
  const query = new URLSearchParams({ page: String(page), pageSize: String(pageSize) })
  if (status) query.set('status', status)
  return apiFetch(`/api/requests?${query}`, { signal })
}
