import { ArrowLeft, CheckCircle2, Info, MessageSquareWarning } from 'lucide-react'
import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { ApiError } from '../../api/client'
import { approveQuotation, financialCheck, quoteProgress, type QuotationSummary } from '../../api/quotations'
import { ConfirmDialog } from '../../components/ConfirmDialog'
import { QuotationTable } from '../../components/QuotationTable'
import { RequestLoadError } from '../../components/RequestInfo'
import { formatDateTime, formatMoney } from '../../utils/format'
import { useQuotationData } from '../procurement/useQuotationData'
import { SAMPLE_REMAINING_BUDGET } from './sampleBudget'

const QUEUE_PATH = '/finance/quote-queue'

/**
 * Màn duyệt báo giá của Finance Officer: xem đề xuất, các báo giá PO đã gửi (rẻ nhất trước) và ngân sách
 * còn lại để đối chiếu, rồi chọn một báo giá và bấm Approve Quotation.
 * Khi duyệt: gọi financial-check (backend đối chiếu ngân sách tháng và hạn mức) rồi approve.
 */
export function QuoteReviewPage() {
  const { id = '' } = useParams()
  const [state, reload] = useQuotationData(id, 'compare')
  const [picked, setPicked] = useState<string | null>(null)
  const [confirming, setConfirming] = useState(false)
  const [busy, setBusy] = useState(false)
  const [result, setResult] = useState<{ kind: 'success' | 'warning' | 'error'; message: string } | null>(null)

  const backLink = (
    <Link to={QUEUE_PATH} className="back-link">
      <ArrowLeft size={16} aria-hidden="true" />
      Back to Quotation Approval Queue
    </Link>
  )

  if (state.kind === 'loading') {
    return (
      <section>
        {backLink}
        <p className="muted">Loading request…</p>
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
  const reviewing = request.status === 'QuotationSubmitted'
  const approved = quotations.find((q) => q.isSelected) ?? null
  // Mặc định chọn báo giá đã qua kiểm tra ngân sách (nếu có); Finance có thể chọn lại.
  const selectedId = reviewing ? (picked ?? progress.confirmedQuoteId) : (approved?.id ?? null)
  const selected = quotations.find((q) => q.id === selectedId) ?? null

  async function approve(quote: QuotationSummary) {
    if (busy) return
    setConfirming(false)
    setBusy(true)
    setResult(null)
    try {
      let version = request.version
      // Bỏ qua bước kiểm tra nếu báo giá này đã được xác nhận ngân sách và xác nhận còn hiệu lực.
      if (progress.confirmedQuoteId !== quote.id) {
        const check = await financialCheck(request.id, quote.id, version)
        if ('status' in check) {
          setResult({
            kind: 'warning',
            message: `The quotations were returned to procurement: ${check.reason}`,
          })
          return
        }
        version = check.version
      }
      await approveQuotation(request.id, quote.id, version)
      setResult({ kind: 'success', message: `Quotation from ${quote.supplierName} approved.` })
    } catch (err) {
      setResult({
        kind: 'error',
        message:
          err instanceof ApiError && err.status === 409
            ? 'The quotation was not approved because the request has changed or a quotation has expired. The latest data has been reloaded.'
            : err instanceof ApiError
              ? err.message
              : 'Could not approve the quotation.',
      })
    } finally {
      setBusy(false)
      setPicked(null)
      reload()
    }
  }

  const remainingAfter = selected ? SAMPLE_REMAINING_BUDGET - selected.grandTotal : null

  return (
    <section className="detail-page entry-page">
      {backLink}

      <div className="page-header">
        <div>
          <h2>Review Quotations</h2>
          <p className="muted">{request.reason}</p>
        </div>
      </div>

      {result && (
        <div className={`notice ${result.kind}`} role={result.kind === 'success' ? 'status' : 'alert'}>
          {result.message}
        </div>
      )}

      {!reviewing && <StatusCallout status={request.status} approved={approved} returnReason={progress.returnReason} />}

      <div className="review-top">
        <div className="panel-card">
          <div className="panel-head">
            <h3>Request</h3>
          </div>
          <div className="panel-body">
            <dl className="request-facts">
              <dt>Requested by</dt>
              <dd>{request.requesterId}</dd>
              {progress.submittedAt && (
                <>
                  <dt>Quotations sent by</dt>
                  <dd>
                    {progress.submittedBy}, {formatDateTime(progress.submittedAt)}
                  </dd>
                </>
              )}
            </dl>
            <div className="table-wrap">
              <table className="data-table">
                <thead>
                  <tr>
                    <th scope="col">Item</th>
                    <th scope="col" className="num">Quantity</th>
                  </tr>
                </thead>
                <tbody>
                  {request.lines.map((line) => (
                    <tr key={line.id}>
                      <td>{line.productName}</td>
                      <td className="num">{line.quantity}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        </div>

        <div className="panel-card">
          <div className="panel-head">
            <h3>Budget Check</h3>
            <span className="status-badge stage-waiting">Sample data</span>
          </div>
          <div className="panel-body">
            <dl className="budget-figures">
              <div>
                <dt>Remaining budget this month</dt>
                <dd>{formatMoney(SAMPLE_REMAINING_BUDGET)}</dd>
              </div>
              <div>
                <dt>{reviewing ? 'Selected quotation' : 'Approved quotation'}</dt>
                <dd>{selected ? formatMoney(selected.grandTotal) : '—'}</dd>
              </div>
              <div>
                <dt>Remaining after approval</dt>
                <dd className={remainingAfter !== null && remainingAfter < 0 ? 'text-danger' : undefined}>
                  {remainingAfter === null ? '—' : formatMoney(remainingAfter)}
                </dd>
              </div>
            </dl>
            <p className="muted small-note">
              The remaining budget shown is a sample figure because the system cannot read the current budget yet.
              When you approve, the system checks the quotation against the real monthly budget and approval limit.
            </p>
          </div>
        </div>
      </div>

      <div className="panel-card">
        <div className="panel-head">
          <h3>Quotations</h3>
          <span className="count-pill">{quotations.length}</span>
        </div>
        <div className="panel-body">
          <p className="muted">
            {reviewing ? 'Select one quotation to approve. ' : ''}Sorted by total price, lowest first. Totals include tax
            and shipping.
          </p>
          <QuotationTable
            quotations={quotations}
            confirmedQuoteId={progress.confirmedQuoteId}
            budget={SAMPLE_REMAINING_BUDGET}
            selection={reviewing ? { selectedId, onSelect: setPicked } : undefined}
          />

          {reviewing && (
            <div className="send-bar">
              <div className="send-bar-row">
                <p className="muted">
                  {selected
                    ? `Selected: ${selected.supplierName} · ${formatMoney(selected.grandTotal)}`
                    : 'No quotation selected.'}
                </p>
                <button
                  type="button"
                  className="icon-text"
                  disabled={!selected || busy}
                  onClick={() => setConfirming(true)}
                >
                  <CheckCircle2 size={16} aria-hidden="true" />
                  {busy ? 'Approving…' : 'Approve Quotation'}
                </button>
              </div>
            </div>
          )}
        </div>
      </div>

      {selected && (
        <ConfirmDialog
          open={confirming}
          title="Approve this quotation?"
          confirmLabel="Approve Quotation"
          onConfirm={() => void approve(selected)}
          onCancel={() => setConfirming(false)}
        >
          <p>
            Approve the quotation from <strong>{selected.supplierName}</strong> for{' '}
            <strong>{formatMoney(selected.grandTotal)}</strong>?
          </p>
          <p className="muted">
            The system first checks it against the current monthly budget and approval limit. If it is over, the
            quotations are returned to procurement instead. After approval, procurement can place the order.
          </p>
        </ConfirmDialog>
      )}
    </section>
  )
}

interface StatusCalloutProps {
  status: string
  approved: QuotationSummary | null
  returnReason: string | null
}

/** Trạng thái khi đề xuất không còn chờ Finance duyệt. */
function StatusCallout({ status, approved, returnReason }: StatusCalloutProps) {
  if (status === 'QuotationReturned') {
    return (
      <div className="callout callout-warning">
        <MessageSquareWarning size={20} aria-hidden="true" />
        <div className="callout-body">
          <strong>Returned to procurement</strong>
          {returnReason && <p className="decision-note">“{returnReason}”</p>}
          <p>Waiting for procurement to update the quotations and send them again.</p>
        </div>
      </div>
    )
  }
  if (approved) {
    return (
      <div className="callout callout-success">
        <CheckCircle2 size={20} aria-hidden="true" />
        <div className="callout-body">
          <strong>Quotation approved</strong>
          <p>
            {approved.supplierName} · {formatMoney(approved.grandTotal)}. Procurement can now place the order.
          </p>
        </div>
      </div>
    )
  }
  return (
    <div className="callout callout-info">
      <Info size={20} aria-hidden="true" />
      <div className="callout-body">
        <strong>Not waiting for finance</strong>
        <p>This request’s quotations are not waiting for finance approval.</p>
      </div>
    </div>
  )
}
