import type { PurchaseOrder } from '../../api/orders'

/** Màu nhãn trạng thái trên màn nhận hàng: còn chờ giao màu xám, đã nhận đủ hoặc đã đóng màu xanh. */
export const RECEIVING_STATUS_CLASS: Record<string, string> = {
  Ordered: 'stage-waiting',
  PartiallyReceived: 'stage-partial',
  Received: 'stage-ready',
  Closed: 'stage-ready',
}

/** Tổng số lượng đã đặt, đã nhận và còn thiếu của cả đơn (cộng mọi mặt hàng). */
export function receivedTotals(order: PurchaseOrder): { ordered: number; received: number; remaining: number } {
  return order.lines.reduce(
    (sum, line) => ({
      ordered: sum.ordered + line.quantity,
      received: sum.received + line.receivedQuantity,
      remaining: sum.remaining + line.remainingQuantity,
    }),
    { ordered: 0, received: 0, remaining: 0 },
  )
}
