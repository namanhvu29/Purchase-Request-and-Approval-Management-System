import { ArrowLeft, Send } from 'lucide-react'
import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { ApiError } from '../../api/client'
import {
  canEditQuotations,
  MAX_QUOTATIONS,
  MIN_QUOTATIONS,
  quoteProgress,
  sendQuotationsToFinance,
  type QuotationSummary,
} from '../../api/quotations'
import type { RequestDetail } from '../../api/requests'
import { ConfirmDialog } from '../../components/ConfirmDialog'
import { QuotationTable } from '../../components/QuotationTable'
import { RequestLoadError } from '../../components/RequestInfo'
import { formatMoney, isPastDate } from '../../utils/format'
import { QuoteStatusCallout } from './QuoteStatusCallout'
import { useQuotationData } from './useQuotationData'

/** So sánh 2–3 báo giá của một đề xuất: rẻ nhất trước, kèm chênh lệch giá và thời gian giao. */
export function CompareQuotationsPage() {
  const { id = '' } = useParams()
  const [state, reload] = useQuotationData(id, 'compare')
  const entryPath = `/procurement/quotations/${id}`

  const backLink = (
    <Link to={entryPath} className="back-link">
      <ArrowLeft size={16} aria-hidden="true" />
      Quotations
    </Link>
  )

  if (state.kind === 'loading') {
    return (
      <section>
        {backLink}
        <p className="muted">Loading quotations…</p>
      </section>
    )
  }

  if (state.kind === 'error') {
    return (
      <section>
        {backLink}
        <RequestLoadError state={state} onRetry={reload} />
      </section>
    )
  }

  const { request, history, quotations } = state
  const progress = quoteProgress(history)
  const enough = quotations.length >= MIN_QUOTATIONS
  const totals = quotations.map((q) => q.grandTotal)
  const lowest = quotations[0]
  const fastest = [...quotations].sort((a, b) => a.leadTimeDays - b.leadTimeDays)[0]

  return (
    <section className="detail-page">
      {backLink}

      <div className="page-header">
        <div>
          <h2>Compare Quotations</h2>
          <p className="muted clamp-2" title={request.reason}>
            {request.reason}
          </p>
        </div>
      </div>

      <div className="detail-card">
        <h3>
          Quotations <span className="muted">({quotations.length})</span>
        </h3>
        {!enough ? (
          <p className="muted">
            Add at least {MIN_QUOTATIONS} quotations before comparing. <Link to={entryPath}>Go to quotations</Link>
          </p>
        ) : (
          <>
            <p className="muted">Sorted by total price, lowest first. Totals include tax and shipping.</p>
            <QuotationTable quotations={quotations} confirmedQuoteId={progress.confirmedQuoteId} />
            <dl className="compare-summary">
              <div>
                <dt>Lowest total</dt>
                <dd>
                  {lowest.supplierName} · {formatMoney(lowest.grandTotal)}
                </dd>
              </div>
              <div>
                <dt>Fastest delivery</dt>
                <dd>
                  {fastest.supplierName} · {fastest.leadTimeDays} day{fastest.leadTimeDays === 1 ? '' : 's'}
                </dd>
              </div>
              <div>
                <dt>Price difference</dt>
                <dd>{formatMoney(Math.max(...totals) - Math.min(...totals))}</dd>
              </div>
            </dl>
            {canEditQuotations(request.status) && (
              <SendToFinance request={request} quotations={quotations} onSent={reload} />
            )}
          </>
        )}
      </div>

      {/* Đã gửi, bị trả lại hoặc đã duyệt: hiện trạng thái (kèm lý do Finance trả lại). */}
      {enough && request.status !== 'NeedApproved' && (
        <QuoteStatusCallout request={request} progress={progress} quotations={quotations} />
      )}
    </section>
  )
}

interface SendProps {
  request: RequestDetail
  quotations: QuotationSummary[]
  onSent: () => void
}

/** Nút cuối bảng so sánh: PO chủ động gửi cả bộ báo giá cho Finance duyệt theo ngân sách hiện tại. */
function SendToFinance({ request, quotations, onSent }: SendProps) {
  const [open, setOpen] = useState(false)
  const [sending, setSending] = useState(false)
  const [error, setError] = useState<{ message: string; conflict: boolean } | null>(null)
  const count = quotations.length
  const expired = quotations.filter((q) => isPastDate(q.validUntil))
  const canSend = count >= MIN_QUOTATIONS && count <= MAX_QUOTATIONS && expired.length === 0

  async function send() {
    if (sending) return
    setOpen(false)
    setSending(true)
    setError(null)
    try {
      await sendQuotationsToFinance(request.id, request.version)
      // Tải lại: đề xuất chuyển sang QuotationSubmitted nên nút gửi biến mất và hiện "Sent to finance".
      onSent()
    } catch (err) {
      const status = err instanceof ApiError ? err.status : 0
      setError({
        conflict: status === 409,
        message:
          status === 409
            ? 'The quotations were not sent. The request has changed, or a quotation has expired. Reload to see the latest quotations.'
            : err instanceof ApiError
              ? err.message
              : 'Could not send the quotations.',
      })
      setSending(false)
    }
  }

  return (
    <div className="send-bar">
      {error && (
        <div className="notice error" role="alert">
          <span>{error.message}</span>
          {error.conflict && (
            <button type="button" className="secondary" onClick={onSent}>
              Reload
            </button>
          )}
        </div>
      )}
      <div className="send-bar-row">
        <p className="muted">
          {expired.length > 0
            ? `${expired.map((q) => q.supplierName).join(', ')} ${expired.length === 1 ? 'has' : 'have'} an expired quotation. Delete it and add a valid one before sending.`
            : `When you have finished comparing, send all ${count} quotations to Finance. Finance checks them against the company’s current budget and approves one.`}
        </p>
        <button type="button" className="icon-text" onClick={() => setOpen(true)} disabled={!canSend || sending}>
          <Send size={16} aria-hidden="true" />
          {sending ? 'Sending…' : 'Send to Finance for Approval'}
        </button>
      </div>

      <ConfirmDialog
        open={open}
        title="Send these quotations to finance?"
        confirmLabel="Send to Finance"
        onConfirm={() => void send()}
        onCancel={() => setOpen(false)}
      >
        <p>All {count} quotations for this request will be sent to Finance for approval:</p>
        <ul className="send-list">
          {quotations.map((q) => (
            <li key={q.id}>
              <span>{q.supplierName}</span>
              <strong>{formatMoney(q.grandTotal)}</strong>
            </li>
          ))}
        </ul>
        <p className="muted">After sending, you cannot add or delete quotations unless Finance returns the request.</p>
      </ConfirmDialog>
    </div>
  )
}
