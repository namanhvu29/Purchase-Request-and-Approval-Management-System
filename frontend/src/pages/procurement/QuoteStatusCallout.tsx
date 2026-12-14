import { ArrowRight, CheckCircle2, Clock, Info, MessageSquareWarning, Send, ShoppingCart } from 'lucide-react'
import { Link } from 'react-router-dom'
import { hasPurchaseOrder } from '../../api/orders'
import { newOrderPath } from './orders/orderFormat'
import {
  canEditQuotations,
  MAX_QUOTATIONS,
  MIN_QUOTATIONS,
  type QuoteProgress,
  type QuotationSummary,
} from '../../api/quotations'
import type { RequestDetail } from '../../api/requests'
import { formatDateTime, formatMoney } from '../../utils/format'

interface Props {
  request: RequestDetail
  progress: QuoteProgress
  quotations: QuotationSummary[]
  /** Ẩn nút trong khung (trang nhập báo giá có nút chính riêng). */
  hideActions?: boolean
}

/**
 * Bước tiếp theo của bộ báo giá. Theo quyết định của nhóm, Approver chỉ duyệt nhu cầu; đủ 2–3 báo giá thì
 * PO gửi cho Finance (QuotationSubmitted). Finance so với ngân sách hiện tại rồi duyệt một báo giá
 * (QuoteApproved) hoặc trả lại cho PO sửa (QuotationReturned). Sau khi duyệt, PO đặt hàng.
 */
export function QuoteStatusCallout({ request, progress, quotations, hideActions }: Props) {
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
          {!hideActions && (
            <Link to={newOrderPath(request.id, 'request')} className="button-link icon-text compare-link">
              <ShoppingCart size={16} aria-hidden="true" />
              Create Purchase Order
            </Link>
          )}
        </div>
      </div>
    )
  }

  if (request.status === 'Rejected' && progress.rejectedAt) {
    return (
      <div className="callout callout-warning">
        <MessageSquareWarning size={20} aria-hidden="true" />
        <div className="callout-body">
          <strong>Quotations rejected by finance</strong>
          <p className="muted">{formatDateTime(progress.rejectedAt)}</p>
          {progress.rejectionReason && <p className="decision-note">“{progress.rejectionReason}”</p>}
          <p>This request is closed and its quotations can no longer be changed.</p>
        </div>
      </div>
    )
  }

  if (hasPurchaseOrder(request.status)) {
    return (
      <div className="callout callout-success">
        <CheckCircle2 size={20} aria-hidden="true" />
        <div className="callout-body">
          <strong>Purchase order created</strong>
          {!hideActions && (
            <Link to={`/procurement/orders/${request.id}`} className="compare-link icon-text">
              View purchase order
              <ArrowRight size={16} aria-hidden="true" />
            </Link>
          )}
        </div>
      </div>
    )
  }

  if (request.status === 'QuotationSubmitted') {
    const confirmed = progress.confirmedQuoteId ? quotations.find((q) => q.id === progress.confirmedQuoteId) : null
    return (
      <div className="callout callout-info">
        <Send size={20} aria-hidden="true" />
        <div className="callout-body">
          <strong>{confirmed ? 'Budget confirmed by finance' : 'Sent to finance'}</strong>
          {progress.submittedAt && (
            <p className="muted">
              Sent{progress.submittedBy ? ` by ${progress.submittedBy}` : ''}, {formatDateTime(progress.submittedAt)}
            </p>
          )}
          <p>
            {confirmed
              ? `Finance confirmed the budget for ${confirmed.supplierName}. Waiting for finance to approve the quotation.`
              : 'Finance is checking these quotations against the company’s current budget. Quotations cannot be changed while finance reviews them.'}
          </p>
        </div>
      </div>
    )
  }

  if (request.status === 'QuotationReturned' && count >= MIN_QUOTATIONS) {
    return (
      <div className="callout callout-warning">
        <MessageSquareWarning size={20} aria-hidden="true" />
        <div className="callout-body">
          <strong>Returned by finance</strong>
          {progress.returnedAt && <p className="muted">{formatDateTime(progress.returnedAt)}</p>}
          {progress.returnReason && <p className="decision-note">“{progress.returnReason}”</p>}
          <p>Update the quotations if needed, then open Compare quotations and send them to finance again.</p>
        </div>
      </div>
    )
  }

  if (!canEditQuotations(request.status)) {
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
