import type { ReactNode } from 'react'
import type { QuotationSummary } from '../api/quotations'
import { formatDate, formatMoney, isPastDate } from '../utils/format'

interface Props {
  /** Theo thứ tự backend trả về (bảng so sánh: rẻ nhất trước). */
  quotations: QuotationSummary[]
  /** Báo giá Finance đã xác nhận ngân sách, nếu có. */
  confirmedQuoteId?: string | null
  /** Cột thao tác cuối mỗi dòng, ví dụ nút xóa. */
  actions?: (quotation: QuotationSummary) => ReactNode
}

/** Bảng báo giá: nhà cung cấp, hạn hiệu lực, thời gian giao, tiền hàng, thuế, phí giao và tổng (VND). */
export function QuotationTable({ quotations, confirmedQuoteId, actions }: Props) {
  const lowest = quotations.length > 1 ? Math.min(...quotations.map((q) => q.grandTotal)) : null
  const fastest = quotations.length > 1 ? Math.min(...quotations.map((q) => q.leadTimeDays)) : null

  return (
    <div className="table-wrap">
      <table className="data-table quote-table">
        <thead>
          <tr>
            <th scope="col">Supplier</th>
            <th scope="col">Valid until</th>
            <th scope="col" className="num">Lead time</th>
            <th scope="col" className="num">Subtotal</th>
            <th scope="col" className="num">Tax</th>
            <th scope="col" className="num">Shipping</th>
            <th scope="col" className="num">Total</th>
            {actions && (
              <th scope="col">
                <span className="visually-hidden">Actions</span>
              </th>
            )}
          </tr>
        </thead>
        <tbody>
          {quotations.map((q) => {
            const expired = isPastDate(q.validUntil)
            const highlighted = q.isSelected || q.id === confirmedQuoteId
            return (
              <tr key={q.id} className={highlighted ? 'highlight-row' : undefined}>
                <td>
                  <div className="quote-supplier">
                    <span>{q.supplierName}</span>
                    <span className="quote-tags">
                      {q.isSelected && <span className="status-badge stage-ready">Approved</span>}
                      {!q.isSelected && q.id === confirmedQuoteId && (
                        <span className="status-badge stage-ready">Finance confirmed</span>
                      )}
                      {q.grandTotal === lowest && <span className="status-badge stage-waiting">Lowest total</span>}
                      {q.leadTimeDays === fastest && <span className="status-badge stage-waiting">Fastest delivery</span>}
                    </span>
                  </div>
                </td>
                <td className={expired ? 'text-danger' : undefined}>
                  {formatDate(q.validUntil)}
                  {expired && ' (expired)'}
                </td>
                <td className="num">
                  {q.leadTimeDays} day{q.leadTimeDays === 1 ? '' : 's'}
                </td>
                <td className="num">{formatMoney(q.subtotal)}</td>
                <td className="num">{formatMoney(q.taxAmount)}</td>
                <td className="num">{formatMoney(q.shippingFee)}</td>
                <td className="num">
                  <strong>{formatMoney(q.grandTotal)}</strong>
                </td>
                {actions && <td className="num">{actions(q)}</td>}
              </tr>
            )
          })}
        </tbody>
      </table>
    </div>
  )
}
