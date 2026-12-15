import { apiFetch } from './client'

// Kiểu dữ liệu theo docs/api-contract.md và backend/PurchaseRequests.Api/Requests/RequestEndpoints.cs.

/** Trạng thái backend frontend đang dùng (enum RequestStatus). */
export const REQUEST_STATUSES = [
  'Draft',
  'Submitted',
  'Returned',
  'NeedApproved',
  'QuotationSubmitted',
  'QuotationReturned',
  'Rejected',
  'QuoteApproved',
  'Ordered',
  'PartiallyReceived',
  'Received',
  'Closed',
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
  QuotationSubmitted: 'Sent to finance',
  QuotationReturned: 'Quotations returned',
  Rejected: 'Rejected',
  QuoteApproved: 'Quotation approved',
  Ordered: 'Ordered',
  PartiallyReceived: 'Partially received',
  Received: 'Received',
  Closed: 'Closed',
}

export interface RequestSummary {
  id: string
  requesterId: string
  reason: string
  /** Mã danh mục sản phẩm; null với đề xuất tạo trước khi có danh mục. */
  categoryCode: string | null
  categoryName: string | null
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

export interface RequestLine {
  id: string
  productName: string
  /** Mặt hàng có sẵn trong danh mục; null là hàng Other do Requester tự nhập tên. */
  catalogItemId: number | null
  quantity: number
}

/** Dữ liệu gửi khi thêm/sửa dòng hàng; có `catalogItemId` thì backend lấy tên theo danh mục. */
export interface LineInputPayload {
  productName: string
  catalogItemId: number | null
  quantity: number
}

export interface RequestDetail extends RequestSummary {
  lines: RequestLine[]
}

/** Giới hạn theo backend (RequestEndpoints.ValidReason/ValidLine). */
export const REASON_MAX_LENGTH = 1000
export const PRODUCT_NAME_MAX_LENGTH = 200
/** `quantity` là kiểu int 32-bit ở backend. */
export const QUANTITY_MAX = 2_147_483_647

/** POST /api/requests — tạo bản nháp (version 1, chưa có dòng hàng); bắt buộc chọn danh mục. */
export function createRequest(reason: string, categoryCode: string): Promise<RequestDetail> {
  return apiFetch('/api/requests', { method: 'POST', body: JSON.stringify({ reason, categoryCode }) })
}

/** POST /api/requests/{id}/lines — mỗi lần thêm dòng, version tăng 1. */
export function addRequestLine(
  requestId: string,
  line: LineInputPayload,
  version: number,
): Promise<RequestDetail> {
  return apiFetch(`/api/requests/${requestId}/lines`, {
    method: 'POST',
    body: JSON.stringify({ ...line, version }),
  })
}

/** POST /api/requests/{id}/submit — Draft/Returned → Submitted; cần ít nhất một dòng hàng. */
export function submitRequest(requestId: string, version: number): Promise<RequestDetail> {
  return apiFetch(`/api/requests/${requestId}/submit`, {
    method: 'POST',
    body: JSON.stringify({ version }),
  })
}

export interface HistoryEvent {
  action: string
  actorId: string
  fromStatus: string | null
  toStatus: string
  reason: string | null
  version: number
  atUtc: string
  snapshotJson: string
}

/** GET /api/requests/{id} */
export function getRequest(requestId: string, signal?: AbortSignal): Promise<RequestDetail> {
  return apiFetch(`/api/requests/${requestId}`, { signal })
}

/** GET /api/requests/{id}/history — sắp xếp từ cũ đến mới. */
export function getRequestHistory(requestId: string, signal?: AbortSignal): Promise<HistoryEvent[]> {
  return apiFetch(`/api/requests/${requestId}/history`, { signal })
}

/**
 * PATCH /api/requests/{id} — sửa lý do và danh mục (Draft/Returned). Đổi danh mục bị từ chối (409)
 * nếu đề xuất còn mặt hàng có sẵn của danh mục cũ.
 */
export function editRequest(
  requestId: string,
  changes: { reason: string; categoryCode: string },
  version: number,
): Promise<RequestDetail> {
  return apiFetch(`/api/requests/${requestId}`, {
    method: 'PATCH',
    body: JSON.stringify({ ...changes, version }),
  })
}

/**
 * PUT /api/requests/{id}/category — đổi danh mục và thay toàn bộ mặt hàng trong một giao dịch.
 * Lỗi ở bất kỳ bước nào thì danh mục và mặt hàng đã lưu vẫn giữ nguyên.
 */
export function changeCategory(
  requestId: string,
  changes: { categoryCode: string; lines: LineInputPayload[] },
  version: number,
): Promise<RequestDetail> {
  return apiFetch(`/api/requests/${requestId}/category`, {
    method: 'PUT',
    body: JSON.stringify({ ...changes, version }),
  })
}

/** PATCH /api/requests/{id}/lines/{lineId} — sửa một dòng hàng (Draft/Returned). */
export function editRequestLine(
  requestId: string,
  lineId: string,
  line: LineInputPayload,
  version: number,
): Promise<RequestDetail> {
  return apiFetch(`/api/requests/${requestId}/lines/${lineId}`, {
    method: 'PATCH',
    body: JSON.stringify({ ...line, version }),
  })
}

/** DELETE /api/requests/{id}/lines/{lineId}?version= — xóa một dòng hàng (Draft/Returned). */
export function deleteRequestLine(requestId: string, lineId: string, version: number): Promise<RequestDetail> {
  return apiFetch(`/api/requests/${requestId}/lines/${lineId}?version=${version}`, { method: 'DELETE' })
}

/** DELETE /api/requests/{id}?version= — xóa (ẩn) bản nháp; chỉ áp dụng cho Draft. */
export function deleteDraft(requestId: string, version: number): Promise<void> {
  return apiFetch(`/api/requests/${requestId}?version=${version}`, { method: 'DELETE' })
}

/** POST /api/requests/{id}/approve-need — Approver khác người lập; Submitted → NeedApproved. */
export function approveNeed(requestId: string, version: number): Promise<RequestDetail> {
  return apiFetch(`/api/requests/${requestId}/approve-need`, {
    method: 'POST',
    body: JSON.stringify({ version }),
  })
}

/** POST /api/requests/{id}/return hoặc /reject — bắt buộc có lý do; Submitted → Returned/Rejected. */
export function decideRequest(
  requestId: string,
  decision: 'return' | 'reject',
  reason: string,
  version: number,
): Promise<RequestDetail> {
  return apiFetch(`/api/requests/${requestId}/${decision}`, {
    method: 'POST',
    body: JSON.stringify({ reason, version }),
  })
}
