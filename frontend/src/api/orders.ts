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
