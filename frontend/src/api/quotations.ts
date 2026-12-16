import { apiFetch, apiFetchBlob, apiPostXml } from './client'
import type { HistoryEvent } from './requests'

/** Một báo giá đã tính tổng tiền, theo `QuoteSummary` của backend. Tiền tệ luôn là VND. */
export interface QuotationSummary {
  id: string
  supplierId: string
  supplierName: string
  /** Ngày dạng yyyy-MM-dd. */
  validUntil: string
  leadTimeDays: number
  subtotal: number
  taxAmount: number
  shippingFee: number
  grandTotal: number
  isSelected: boolean
  note: string | null
}

export interface QuotationComparison {
  requestId: string
  status: string
  version: number
  /** Backend sắp theo tổng tiền tăng dần, rồi theo số ngày giao hàng. */
  quotations: QuotationSummary[]
}

/** GET /api/requests/{id}/quotations — các báo giá theo thứ tự nhập. */
export function listQuotations(requestId: string, signal?: AbortSignal): Promise<QuotationSummary[]> {
  return apiFetch(`/api/requests/${requestId}/quotations`, { signal })
}

/** GET /api/requests/{id}/quotations/compare — các báo giá của đề xuất, rẻ nhất trước. */
export function compareQuotations(requestId: string, signal?: AbortSignal): Promise<QuotationComparison> {
  return apiFetch(`/api/requests/${requestId}/quotations/compare`, { signal })
}

export interface Supplier {
  id: string
  code: string
  name: string
  contactEmail: string | null
  /** Mỗi nhà cung cấp thuộc đúng một danh mục sản phẩm. */
  categoryCode: string
}

/** GET /api/suppliers — danh sách nhà cung cấp, theo tên A–Z. */
export function listSuppliers(categoryCode?: string | null, signal?: AbortSignal): Promise<Supplier[]> {
  const query = categoryCode ? `?category=${encodeURIComponent(categoryCode)}` : ''
  return apiFetch(`/api/suppliers${query}`, { signal })
}

export interface NewQuotation {
  supplierId: string
  /** yyyy-MM-dd, không được trước hôm nay. */
  validUntil: string
  leadTimeDays: number
  shippingFee: number
  /** Phần trăm, 0–100. */
  taxRate: number
  /** Mỗi dòng hàng của đề xuất phải có đúng một đơn giá > 0, tối đa 2 chữ số thập phân. */
  lines: { requestLineId: string; unitPrice: number }[]
}

/**
 * POST /api/requests/{id}/quotations — Procurement Officer thêm báo giá (VND) cho đề xuất NeedApproved.
 * Tối đa 3 báo giá, mỗi nhà cung cấp một báo giá. Trả về phiên bản mới của đề xuất.
 */
export function createQuotation(
  requestId: string,
  quotation: NewQuotation,
  version: number,
): Promise<{ id: string; version: number }> {
  return apiFetch(`/api/requests/${requestId}/quotations`, {
    method: 'POST',
    body: JSON.stringify({ ...quotation, currency: 'VND', version }),
  })
}

/** Import a quotation XML file while the request is open for Procurement editing. */
export function importQuotationXml(
  requestId: string,
  file: File,
  version: number,
): Promise<{ id: string; supplierId: string; supplierCode: string; version: number }> {
  return apiPostXml(`/api/requests/${requestId}/quotations/import-xml?version=${version}`, file)
}

/** Download the XML representation of a saved quotation. */
export function exportQuotationXml(requestId: string, quoteId: string): Promise<Blob> {
  return apiFetchBlob(`/api/requests/${requestId}/quotations/${quoteId}/export-xml`, 'application/xml')
}

/** DELETE /api/requests/{id}/quotations/{quoteId}?version= — xóa báo giá; cũng hủy xác nhận ngân sách nếu có. */
export function deleteQuotation(requestId: string, quoteId: string, version: number): Promise<{ version: number }> {
  return apiFetch(`/api/requests/${requestId}/quotations/${quoteId}?version=${version}`, { method: 'DELETE' })
}

/**
 * POST /api/requests/{id}/quotations/submit — PO gửi cả bộ 2–3 báo giá hợp lệ cho Finance duyệt.
 * NeedApproved/QuotationReturned → QuotationSubmitted; sau khi gửi không thêm/xóa báo giá được nữa.
 */
export function sendQuotationsToFinance(requestId: string, version: number): Promise<unknown> {
  return apiFetch(`/api/requests/${requestId}/quotations/submit`, {
    method: 'POST',
    body: JSON.stringify({ version }),
  })
}

/** Số báo giá tối thiểu và tối đa backend yêu cầu trước khi duyệt. */
export const MIN_QUOTATIONS = 2
export const MAX_QUOTATIONS = 3

/** Kết quả kiểm tra ngân sách: đạt thì có `quoteId`; vượt ngân sách thì đề xuất bị trả về QuotationReturned. */
export type FinancialCheckResult =
  | { version: number; quoteId: string; amount: number }
  | { id: string; status: 'QuotationReturned'; version: number; reason: string }

export interface MonthlyBudget {
  monthKey: number
  availableAmount: number
}

/** Số dư ngân sách tháng hiện tại theo đồng hồ UTC của backend. */
export function getCurrentBudget(signal?: AbortSignal): Promise<MonthlyBudget> {
  return apiFetch('/api/config/budgets/current', { signal })
}

/**
 * POST /api/requests/{id}/quotations/{quoteId}/financial-check — Finance đối chiếu tổng tiền của báo giá
 * với ngân sách tháng hiện tại. Chỉ khi đề xuất ở QuotationSubmitted.
 */
export function financialCheck(requestId: string, quoteId: string, version: number): Promise<FinancialCheckResult> {
  return apiFetch(`/api/requests/${requestId}/quotations/${quoteId}/financial-check`, {
    method: 'POST',
    body: JSON.stringify({ version }),
  })
}

/**
 * POST /api/requests/{id}/quotations/{quoteId}/approve — Finance duyệt báo giá đã qua kiểm tra ngân sách.
 * QuotationSubmitted → QuoteApproved.
 */
export function approveQuotation(requestId: string, quoteId: string, version: number): Promise<unknown> {
  return apiFetch(`/api/requests/${requestId}/quotations/${quoteId}/approve`, {
    method: 'POST',
    body: JSON.stringify({ version }),
  })
}

/**
 * POST /api/requests/{id}/quotations/return | reject — Finance trả cả bộ báo giá về cho PO
 * (QuotationSubmitted → QuotationReturned, PO sửa và gửi lại được) hoặc từ chối đề xuất
 * (QuotationSubmitted → Rejected, kết thúc). Cả hai bắt buộc có lý do, tối đa 1000 ký tự.
 */
export function decideQuotations(
  requestId: string,
  decision: 'return' | 'reject',
  reason: string,
  version: number,
): Promise<unknown> {
  return apiFetch(`/api/requests/${requestId}/quotations/${decision}`, {
    method: 'POST',
    body: JSON.stringify({ reason, version }),
  })
}

/** PO chỉ thêm, xóa và gửi báo giá khi chưa gửi cho Finance, hoặc khi Finance đã trả lại. */
export function canEditQuotations(status: string): boolean {
  return status === 'NeedApproved' || status === 'QuotationReturned'
}

/** Tiến độ của bước báo giá, suy ra từ lịch sử vì API danh sách không trả các thông tin này. */
export interface QuoteProgress {
  quotationCount: number
  /** Báo giá Finance đã xác nhận ngân sách, nếu xác nhận đó còn hiệu lực. */
  confirmedQuoteId: string | null
  confirmedAmount: number | null
  confirmedBy: string | null
  /** Lần gửi Finance gần nhất. */
  submittedAt: string | null
  submittedBy: string | null
  /** Lần Finance trả lại gần nhất (lý do do Finance nhập hoặc do vượt ngân sách). */
  returnedAt: string | null
  returnReason: string | null
  rejectedAt: string | null
  rejectionReason: string | null
}

// Các thay đổi làm xác nhận ngân sách mất hiệu lực (backend xóa bản xác nhận khi có các thay đổi này).
const INVALIDATES_CHECK = new Set([
  'QuotationDeleted',
  'ReasonEdited',
  'CategoryChanged',
  'LinesReplaced',
  'LineAdded',
  'LineEdited',
  'LineDeleted',
])

export function quoteProgress(history: HistoryEvent[]): QuoteProgress {
  let quotationCount = 0
  let confirmed: { quoteId: string | null; amount: number | null; by: string } | null = null
  let submitted: { at: string; by: string } | null = null
  let returned: { at: string; reason: string | null } | null = null
  let rejected: { at: string; reason: string | null } | null = null
  for (const event of history) {
    if (event.action === 'QuotationsSubmitted' || event.action === 'QuotationsResubmitted') {
      submitted = { at: event.atUtc, by: event.actorId }
    } else if (event.action === 'QuotationsReturned') {
      returned = { at: event.atUtc, reason: event.reason }
      confirmed = null
    } else if (event.action === 'QuotationsRejected') {
      rejected = { at: event.atUtc, reason: event.reason }
      confirmed = null
    }
    if (event.action === 'QuotationAdded') quotationCount++
    else if (event.action === 'QuotationDeleted') quotationCount = Math.max(0, quotationCount - 1)
    if (INVALIDATES_CHECK.has(event.action)) confirmed = null
    if (event.action === 'BudgetConfirmed') {
      const snapshot = parseSnapshot(event.snapshotJson)
      confirmed = { quoteId: snapshot.quoteId, amount: snapshot.amount, by: event.actorId }
    }
  }
  return {
    quotationCount,
    confirmedQuoteId: confirmed?.quoteId ?? null,
    confirmedAmount: confirmed?.amount ?? null,
    confirmedBy: confirmed?.by ?? null,
    submittedAt: submitted?.at ?? null,
    submittedBy: submitted?.by ?? null,
    returnedAt: returned?.at ?? null,
    returnReason: returned?.reason ?? null,
    rejectedAt: rejected?.at ?? null,
    rejectionReason: rejected?.reason ?? null,
  }
}

function parseSnapshot(json: string): { quoteId: string | null; amount: number | null } {
  try {
    const value = JSON.parse(json) as Record<string, unknown>
    const quoteId = value.quoteId ?? value.QuoteId
    const amount = value.amount ?? value.Amount
    return {
      quoteId: typeof quoteId === 'string' ? quoteId : null,
      amount: typeof amount === 'number' ? amount : null,
    }
  } catch {
    return { quoteId: null, amount: null }
  }
}
