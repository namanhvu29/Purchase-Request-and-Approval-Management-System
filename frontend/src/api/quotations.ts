import { apiFetch } from './client'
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
}

/** GET /api/suppliers — danh sách nhà cung cấp, theo tên A–Z. */
export function listSuppliers(signal?: AbortSignal): Promise<Supplier[]> {
  return apiFetch('/api/suppliers', { signal })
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

/** DELETE /api/requests/{id}/quotations/{quoteId}?version= — xóa báo giá; cũng hủy xác nhận ngân sách nếu có. */
export function deleteQuotation(requestId: string, quoteId: string, version: number): Promise<{ version: number }> {
  return apiFetch(`/api/requests/${requestId}/quotations/${quoteId}?version=${version}`, { method: 'DELETE' })
}

/**
 * PO gửi cả bộ 2–3 báo giá của đề xuất cho Finance duyệt theo ngân sách hiện tại.
 * TODO: Nam Anh đang làm endpoint này; đường dẫn và body dưới đây là tạm, cần sửa theo API thật.
 * Khi backend chưa có, lệnh gọi trả 404/405 và trang hiện thông báo chưa dùng được.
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

/** Tiến độ của bước báo giá, suy ra từ lịch sử vì API danh sách không trả các thông tin này. */
export interface QuoteProgress {
  quotationCount: number
  /** Báo giá Finance đã xác nhận ngân sách, nếu xác nhận đó còn hiệu lực. */
  confirmedQuoteId: string | null
  confirmedAmount: number | null
  confirmedBy: string | null
}

// Các thay đổi làm xác nhận ngân sách mất hiệu lực (backend xóa bản xác nhận khi có các thay đổi này).
const INVALIDATES_CHECK = new Set(['QuotationDeleted', 'ReasonEdited', 'LineAdded', 'LineEdited', 'LineDeleted'])

export function quoteProgress(history: HistoryEvent[]): QuoteProgress {
  let quotationCount = 0
  let confirmed: { quoteId: string | null; amount: number | null; by: string } | null = null
  for (const event of history) {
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
