import { CheckCircle2, Clock, Info } from 'lucide-react'
import { MAX_QUOTATIONS, MIN_QUOTATIONS, type QuoteProgress, type QuotationSummary } from '../../api/quotations'
import type { RequestDetail } from '../../api/requests'
import { formatMoney } from '../../utils/format'

interface Props {
  request: RequestDetail
  progress: QuoteProgress
  quotations: QuotationSummary[]
}

/**
 * Bước tiếp theo của bộ báo giá. Theo quyết định của nhóm, Approver chỉ duyệt nhu cầu; đủ 2–3 báo giá thì
 * PO gửi cho Finance so sánh với ngân sách hiện tại và duyệt báo giá, sau đó PO đặt hàng.
 * Chưa phân biệt "đã gửi" vì API gửi chưa có.
 */
export function QuoteStatusCallout({ request, progress, quotations }: Props) {
  const count = quotations.length

  if (request.status === 'QuoteApproved') {
    const selected = quotations.find((q) => q.isSelected)
    return (
      <div className="callout callout-success">
        <CheckCircle2 size={20} aria-hidden="true" />
        <div className="callout-body">
          <strong>Quotation approved</strong>
          {selected && (
            <p>
              {selected.supplierName} · {formatMoney(selected.grandTotal)}
            </p>
          )}
          <p>You can now create the purchase order from this quotation.</p>
        </div>
      </div>
    )
  }

  if (request.status !== 'NeedApproved') {
    return (
      <div className="callout callout-info">
        <Info size={20} aria-hidden="true" />
        <div className="callout-body">
          <strong>Not at the quotation stage</strong>
          <p>Quotations can only be added while the request’s need is approved.</p>
        </div>
      </div>
    )
  }

  if (count < MIN_QUOTATIONS) {
    const missing = MIN_QUOTATIONS - count
    return (
      <div className="callout callout-info">
        <Info size={20} aria-hidden="true" />
        <div className="callout-body">
          <strong>{count === 0 ? 'No quotations yet' : `${count} quotation saved`}</strong>
          <p>
            Add {missing} more quotation{missing === 1 ? '' : 's'} (from {MIN_QUOTATIONS} to {MAX_QUOTATIONS} suppliers)
            before you can compare them.
          </p>
        </div>
      </div>
    )
  }

  if (!progress.confirmedQuoteId) {
    return (
      <div className="callout callout-info">
        <Clock size={20} aria-hidden="true" />
        <div className="callout-body">
          <strong>Ready to send to finance</strong>
          <p>
            Open Compare quotations to review them, then send the quotations to Finance. Finance checks them against
            the company’s current budget and approves one. After that you can place the order.
            {count < MAX_QUOTATIONS && ' You can still add one more quotation before sending.'}
          </p>
        </div>
      </div>
    )
  }

  const confirmed = quotations.find((q) => q.id === progress.confirmedQuoteId)
  return (
    <div className="callout callout-info">
      <Clock size={20} aria-hidden="true" />
      <div className="callout-body">
        <strong>Budget confirmed by finance</strong>
        <p>
          Finance confirmed the budget{confirmed ? ` for ${confirmed.supplierName}` : ''}. Waiting for the quotation
          approval to be completed.
        </p>
      </div>
    </div>
  )
}
