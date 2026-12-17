import { apiFetch, apiFetchBlob } from './client'

// API tổng hợp Dashboard của Finance Officer (issue #15, DB-04).
// Tiền đã gồm thuế và phí vận chuyển phân bổ theo dòng; đề xuất chưa có báo giá vẫn được đếm nhưng tiền là null.

export interface DashboardKpis {
  requestCount: number
  unquotedRequestCount: number
  rejectedOrReturnedCount: number
  totalQuotedRequestAmount: number | null
  subtotalOrderAmount: number
  totalTaxAmount: number
  totalShippingFee: number
  totalOrderAmount: number
  /** Đơn còn thiếu hàng: chưa nhận gì hoặc mới nhận một phần. */
  awaitingDeliveryCount: number
  fullyReceivedCount: number
  missingQuantity: number
}

export interface OrderAmountByDate {
  /** yyyy-MM-dd (UTC). */
  date: string
  subtotalAmount: number
  taxAmount: number
  shippingFee: number
  amount: number | null
  orderCount: number
}

export interface RequestsByStatus {
  status: string
  count: number
  unquotedCount: number
  amount: number | null
}

export interface CategorySummaryRow {
  categoryId: number
  categoryCode: string
  categoryName: string
  requestCount: number
  awaitingDeliveryOrderCount: number
  orderCount: number
  quantity: number
  missingQuantity: number
  subtotalAmount: number
  taxAmount: number
  shippingFee: number
  amount: number
}

export interface DashboardSummary {
  filter: { fromDate: string; toDate: string }
  kpis: DashboardKpis
  charts: { orderAmountByDate: OrderAmountByDate[]; requestsByStatus: RequestsByStatus[] }
  categorySummary: CategorySummaryRow[]
}

/** GET /api/dashboard/fo/summary?fromDate=&toDate= — chỉ Finance Officer; 400 nếu fromDate sau toDate. */
export function getDashboardSummary(fromDate: string, toDate: string, signal?: AbortSignal): Promise<DashboardSummary> {
  const query = new URLSearchParams({ fromDate, toDate })
  return apiFetch(`/api/dashboard/fo/summary?${query}`, { signal })
}

/** CSV contains purchase order line details for the selected UTC date range. */
export function exportDashboardCsv(fromDate: string, toDate: string): Promise<Blob> {
  const query = new URLSearchParams({ fromDate, toDate })
  return apiFetchBlob(`/api/dashboard/fo/export?${query}`, 'text/csv')
}
