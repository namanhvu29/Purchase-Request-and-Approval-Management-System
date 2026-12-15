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
  /** Cột chọn một báo giá (radio) ở đầu mỗi dòng, dùng ở màn duyệt của Finance. */
  selection?: { selectedId: string | null; onSelect: (id: string) => void }
  /** Ngân sách còn lại để gắn nhãn "Over budget" cho báo giá có tổng vượt quá. */
  budget?: number
}

/** Bảng báo giá: nhà cung cấp, hạn hiệu lực, thời gian giao, tiền hàng, thuế, phí giao và tổng (VND). */
export function QuotationTable({ quotations, confirmedQuoteId, actions, selection, budget }: Props) {
  const lowest = quotations.length > 1 ? Math.min(...quotations.map((q) => q.grandTotal)) : null
  const fastest = quotations.length > 1 ? Math.min(...quotations.map((q) => q.leadTimeDays)) : null

  return (
    <div className="table-wrap">
      <table className="data-table quote-table">
        <thead>
          <tr>
            {selection && (
              <th scope="col">
                <span className="visually-hidden">Select</span>
              </th>
            )}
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
            const chosen = selection?.selectedId === q.id
            const highlighted = q.isSelected || q.id === confirmedQuoteId || chosen
            const overBudget = budget !== undefined && q.grandTotal > budget
            return (
              <tr
                key={q.id}
                className={[highlighted ? 'highlight-row' : '', selection ? 'clickable-row' : ''].join(' ').trim() || undefined}
                onClick={selection ? () => selection.onSelect(q.id) : undefined}
              >
                {selection && (
                  <td className="select-cell">
                    <input
                      type="radio"
                      name="quotation"
                      checked={chosen}
                      onChange={() => selection.onSelect(q.id)}
                      aria-label={`Select quotation from ${q.supplierName}`}
                    />
                  </td>
                )}
                <td>
                  <div className="quote-supplier">
                    <span>{q.supplierName}</span>
                    <span className="quote-tags">
                      {q.isSelected && <span className="status-badge stage-ready">Approved</span>}
                      {!q.isSelected && q.id === confirmedQuoteId && (
                        <span className="status-badge stage-ready">Finance confirmed</span>
                      )}
                      {q.grandTotal === lowest && <span className="status-badge badge-best">Lowest total</span>}
                      {q.leadTimeDays === fastest && <span className="status-badge badge-best">Fastest delivery</span>}
                      {overBudget && <span className="status-badge status-rejected">Over budget</span>}
                    </span>
                  </div>
                </td>
                <td className={expired ? 'text-danger' : undefined}>
                  {formatDate(q.validUntil)}
                  {expired && ' (expired)'}
                </td>
                <td className={q.leadTimeDays === fastest ? 'num best-value' : 'num'}>
                  {q.leadTimeDays} day{q.leadTimeDays === 1 ? '' : 's'}
                </td>
                <td className="num">{formatMoney(q.subtotal)}</td>
                <td className="num">{formatMoney(q.taxAmount)}</td>
                <td className="num">{formatMoney(q.shippingFee)}</td>
                <td className={q.grandTotal === lowest ? 'num best-value' : 'num'}>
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
