import { apiFetch, apiFetchText } from './client'
import type { RequestStatus } from './requests'

// Kiểu dữ liệu theo backend/PurchaseRequests.Api/Orders.cs (issue #5).

export interface PurchaseOrderLine {
  id: string
  requestLineId: string
  productName: string
  quantity: number
  unitPrice: number
  receivedQuantity: number
  remainingQuantity: number
}

/** Một dòng của một đợt giao: mặt hàng trên đơn và số lượng nhận đợt đó. */
export interface GoodsReceiptLine {
  purchaseOrderLineId: string
  quantity: number
}

/** Một đợt giao hàng Finance đã ghi nhận; không sửa hay xóa được. */
export interface GoodsReceipt {
  id: string
  recordedBy: string
  receivedAtUtc: string
  lines: GoodsReceiptLine[]
}

/** Xác nhận bàn giao của Finance sau khi nhận đủ hàng; mỗi đơn một lần, không sửa được. */
export interface Handover {
  signedBy: string
  signedAtUtc: string
  note: string
}

export interface PurchaseOrder {
  id: string
  requestId: string
  quotationId: string
  supplierId: string
  supplierName: string
  currency: string
  subtotal: number
  taxAmount: number
  shippingFee: number
  grandTotal: number
  createdBy: string
  createdAtUtc: string
  status: string
  version: number
  lines: PurchaseOrderLine[]
  /** Các đợt giao, cũ nhất trước. */
  receipts: GoodsReceipt[]
  /** null khi chưa xác nhận bàn giao. */
  handover: Handover | null
}

/** GET /api/requests/{id}/order — 404 nếu đề xuất chưa có đơn hàng. */
export function getPurchaseOrder(requestId: string, signal?: AbortSignal): Promise<PurchaseOrder> {
  return apiFetch(`/api/requests/${requestId}/order`, { signal })
}

/**
 * POST /api/requests/{id}/order — Procurement Officer tạo đơn hàng từ báo giá Finance đã duyệt.
 * Chỉ khi QuoteApproved; mỗi đề xuất một đơn. QuoteApproved → Ordered. Dòng hàng và giá được lưu cố định.
 */
export function createPurchaseOrder(requestId: string, version: number): Promise<PurchaseOrder> {
  return apiFetch(`/api/requests/${requestId}/order`, { method: 'POST', body: JSON.stringify({ version }) })
}

/**
 * POST /api/requests/{id}/order/receipts — Finance Officer ghi nhận một đợt giao.
 * Chỉ khi Ordered/PartiallyReceived; mỗi mặt hàng một dòng, số lượng dương và không vượt số còn thiếu.
 * Nhận đủ mọi mặt hàng thì chuyển Received, chưa đủ thì PartiallyReceived. Trả đơn hàng sau khi ghi nhận.
 */
export function recordReceipt(requestId: string, lines: GoodsReceiptLine[], version: number): Promise<PurchaseOrder> {
  return apiFetch(`/api/requests/${requestId}/order/receipts`, {
    method: 'POST',
    body: JSON.stringify({ lines, version }),
  })
}

/** Ghi chú bàn giao tối đa 1000 ký tự (backend). */
export const HANDOVER_NOTE_MAX_LENGTH = 1000

/**
 * POST /api/requests/{id}/order/handover — Finance Officer xác nhận bàn giao.
 * Chỉ khi Received (đã nhận đủ mọi mặt hàng) và chưa xác nhận; ghi chú không bắt buộc. Trạng thái không đổi.
 */
export function confirmHandover(requestId: string, note: string, version: number): Promise<PurchaseOrder> {
  return apiFetch(`/api/requests/${requestId}/order/handover`, {
    method: 'POST',
    body: JSON.stringify({ note, version }),
  })
}

/** Trạng thái còn chờ giao hàng: Finance ghi nhận được đợt giao. */
export const RECEIVABLE_STATUSES = ['Ordered', 'PartiallyReceived'] as const satisfies readonly RequestStatus[]

export function canReceive(status: string): boolean {
  return (RECEIVABLE_STATUSES as readonly string[]).includes(status)
}

/** Trạng thái đã có đơn hàng (đặt hàng, nhận hàng, đóng). */
export const ORDERED_STATUSES = ['Ordered', 'PartiallyReceived', 'Received', 'Closed'] as const satisfies readonly RequestStatus[]

export function hasPurchaseOrder(status: string): boolean {
  return (ORDERED_STATUSES as readonly string[]).includes(status)
}

/** Một dòng giá của báo giá: tên hàng, số lượng đã duyệt và đơn giá. */
export interface QuotedLine {
  productName: string
  quantity: number
  unitPrice: number
}

/**
 * Đơn giá từng mặt hàng của một báo giá. API báo giá (JSON) chỉ trả tổng tiền, nên đọc từ
 * GET /api/requests/{id}/quotations/{quoteId}/export-xml (QA-03) — cùng dữ liệu backend dùng khi tạo đơn.
 */
export async function getQuotedLines(requestId: string, quoteId: string, signal?: AbortSignal): Promise<QuotedLine[]> {
  const xml = await apiFetchText(
    `/api/requests/${requestId}/quotations/${quoteId}/export-xml`,
    'application/xml',
    signal,
  )
  const doc = new DOMParser().parseFromString(xml, 'application/xml')
  if (doc.getElementsByTagName('parsererror').length > 0) throw new Error('Invalid quotation XML.')
  const text = (el: Element, name: string) => el.getElementsByTagNameNS('*', name)[0]?.textContent?.trim() ?? ''
  return Array.from(doc.getElementsByTagNameNS('*', 'line')).map((line) => ({
    productName: text(line, 'productName'),
    quantity: Number(text(line, 'quantity')),
    unitPrice: Number(text(line, 'unitPrice')),
  }))
}
