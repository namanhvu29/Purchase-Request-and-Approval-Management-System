/** Số đơn hàng hiển thị: 8 ký tự đầu của mã đơn, có tiền tố PO. */
export function orderNumber(orderId: string): string {
  return `PO-${orderId.slice(0, 8).toUpperCase()}`
}

/** Nhãn trạng thái đơn hàng theo trạng thái đề xuất. */
export const ORDER_STATUS_TEXT: Record<string, string> = {
  Ordered: 'Ordered',
  PartiallyReceived: 'Partially received',
  Received: 'Received',
  Closed: 'Closed',
}

/**
 * Đường dẫn form Create Purchase Order. `from=request` khi mở từ trang báo giá của đề xuất, để Back và Cancel
 * quay về đúng đề xuất đó; không có `from` thì quay về danh sách Purchase Orders.
 */
export function newOrderPath(requestId: string, from: 'request' | 'orders'): string {
  const params = new URLSearchParams({ request: requestId })
  if (from === 'request') params.set('from', 'request')
  return `/procurement/orders/new?${params}`
}
