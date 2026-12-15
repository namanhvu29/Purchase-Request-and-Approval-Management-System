import { ArrowLeft, CheckCircle2, Info, MessageSquareWarning, Undo2, XCircle } from 'lucide-react'
import { useEffect, useState } from 'react'
import { Link, useLocation, useNavigate, useParams } from 'react-router-dom'
import { ApiError } from '../../api/client'
import {
  approveQuotation,
  decideQuotations,
  financialCheck,
  getCurrentBudget,
  quoteProgress,
  type QuotationSummary,
} from '../../api/quotations'
import { REASON_MAX_LENGTH } from '../../api/requests'
import { ConfirmDialog } from '../../components/ConfirmDialog'
import { QuotationTable } from '../../components/QuotationTable'
import { RequestLoadError } from '../../components/RequestInfo'
import { formatDateTime, formatMoney } from '../../utils/format'
import { useQuotationData } from '../procurement/useQuotationData'

const QUEUE_PATH = '/finance/quote-queue'

type Decision = 'return' | 'reject'

const DECISION_TEXT: Record<Decision, { title: string; confirm: string; label: string; placeholder: string; hint: string; notice: string }> = {
  return: {
    title: 'Return these quotations to procurement?',
    confirm: 'Return quotations',
    label: 'What should procurement change?',
    placeholder: 'e.g. Please get a quotation with a lower delivery fee',
    hint: 'Procurement will see this note, can update the quotations and send them again.',
    notice: 'Quotations returned to procurement.',
  },
  reject: {
    title: 'Reject this request?',
    confirm: 'Reject request',
    label: 'Reason for rejecting',
    placeholder: 'e.g. There is no budget for this purchase this month',
    hint: 'Rejection is final. Procurement cannot send quotations for this request again.',
    notice: 'Request rejected.',
  },
}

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
  const [deciding, setDeciding] = useState<Decision | null>(null)
  const [note, setNote] = useState('')
  const navigate = useNavigate()
  // Về hàng chờ với bộ lọc (status, page) hàng chờ truyền sang khi mở đề xuất.
  const location = useLocation()
  const queueSearch = (location.state as { queueSearch?: string } | null)?.queueSearch
  const queuePath = queueSearch ? `${QUEUE_PATH}?${queueSearch}` : QUEUE_PATH
  const [busy, setBusy] = useState(false)
  const [result, setResult] = useState<{ kind: 'success' | 'warning' | 'error'; message: string } | null>(null)
  const [budget, setBudget] = useState<number | null>(null)
  const [budgetError, setBudgetError] = useState<string | null>(null)
  const [budgetReloadKey, setBudgetReloadKey] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    getCurrentBudget(controller.signal)
      .then((value) => {
        setBudget(value.availableAmount)
        setBudgetError(null)
      })
      .catch((err: unknown) => {
        if (controller.signal.aborted) return
        setBudget(null)
        setBudgetError(err instanceof ApiError && err.status === 404
          ? 'Monthly budget has not been configured.'
          : 'Could not load the current monthly budget.')
      })
    return () => controller.abort()
  }, [budgetReloadKey])

  const backLink = (
    <Link to={queuePath} className="back-link">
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
            ? 'The quotation was not approved because the request changed, a quotation expired, or the remaining budget is insufficient. The latest data has been reloaded.'
            : err instanceof ApiError
              ? err.message
              : 'Could not approve the quotation.',
      })
    } finally {
      setBusy(false)
      setPicked(null)
      reload()
      setBudgetReloadKey((key) => key + 1)
    }
  }

  const trimmedNote = note.trim()

  function openDecision(decision: Decision) {
    setNote('')
    setResult(null)
    setDeciding(decision)
  }

  // Trả lại / từ chối: xong thì về hàng chờ kèm thông báo; đề xuất vẫn mở xem được từ bộ lọc
  // Returned to procurement / Rejected.
  async function decide() {
    if (!deciding || busy || !trimmedNote) return
    const decision = deciding
    setDeciding(null)
    setBusy(true)
    setResult(null)
    try {
      await decideQuotations(request.id, decision, trimmedNote, request.version)
      navigate(queuePath, { state: { notice: DECISION_TEXT[decision].notice } })
    } catch (err) {
      setResult({
        kind: 'error',
        message:
          err instanceof ApiError && err.status === 409
            ? 'Nothing was saved because the request has changed or was already decided. The latest data has been reloaded.'
            : err instanceof ApiError
              ? err.message
              : 'Could not save your decision.',
      })
      setBusy(false)
      reload()
    }
  }

  const remainingAfter = budget !== null && selected
    ? budget - (reviewing ? selected.grandTotal : 0)
    : null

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

      {!reviewing && (
        <StatusCallout
          status={request.status}
          approved={approved}
          returnReason={progress.returnReason}
          rejection={progress.rejectedAt ? { at: progress.rejectedAt, reason: progress.rejectionReason } : null}
        />
      )}

      <div className="review-top">
        <div className="panel-card">
          <div className="panel-head">
            <h3>Request</h3>
          </div>
          <div className="panel-body">
            <dl className="request-facts">
              <dt>Category</dt>
              <dd>{request.categoryName ?? '—'}</dd>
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
            <span className="status-badge stage-ready">Current balance</span>
          </div>
          <div className="panel-body">
            <dl className="budget-figures">
              <div>
                <dt>Remaining budget this month</dt>
                <dd>{budget === null ? '—' : formatMoney(budget)}</dd>
              </div>
              <div>
                <dt>{reviewing ? 'Selected quotation' : 'Approved quotation'}</dt>
                <dd>{selected ? formatMoney(selected.grandTotal) : '—'}</dd>
              </div>
              <div>
                <dt>{reviewing ? 'Remaining after approval' : 'Current remaining budget'}</dt>
                <dd className={remainingAfter !== null && remainingAfter < 0 ? 'text-danger' : undefined}>
                  {remainingAfter === null ? '—' : formatMoney(remainingAfter)}
                </dd>
              </div>
            </dl>
            {budgetError && <p className="text-danger small-note" role="alert">{budgetError}</p>}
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
            budget={reviewing ? budget ?? undefined : undefined}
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
                <div className="decision-buttons">
                  <button
                    type="button"
                    className="danger-outline icon-text"
                    disabled={busy}
                    onClick={() => openDecision('reject')}
                  >
                    <XCircle size={16} aria-hidden="true" />
                    Reject
                  </button>
                  <button
                    type="button"
                    className="warning-outline icon-text"
                    disabled={busy}
                    onClick={() => openDecision('return')}
                  >
                    <Undo2 size={16} aria-hidden="true" />
                    Return to procurement
                  </button>
                  <button
                    type="button"
                    className="icon-text"
                    disabled={!selected || busy}
                    onClick={() => setConfirming(true)}
                  >
                    <CheckCircle2 size={16} aria-hidden="true" />
                    {busy ? 'Saving…' : 'Approve Quotation'}
                  </button>
                </div>
              </div>
            </div>
          )}
        </div>
      </div>

      <ConfirmDialog
        open={deciding !== null}
        title={deciding ? DECISION_TEXT[deciding].title : ''}
        confirmLabel={deciding ? DECISION_TEXT[deciding].confirm : ''}
        danger={deciding === 'reject'}
        confirmDisabled={!trimmedNote || trimmedNote.length > REASON_MAX_LENGTH}
        onConfirm={() => void decide()}
        onCancel={() => setDeciding(null)}
      >
        {deciding && (
          <div className="field">
            <label htmlFor="finance-decision-note">
              {DECISION_TEXT[deciding].label} <span className="required">*</span>
            </label>
            <textarea
              id="finance-decision-note"
              rows={3}
              value={note}
              onChange={(e) => setNote(e.target.value)}
              maxLength={REASON_MAX_LENGTH}
              placeholder={DECISION_TEXT[deciding].placeholder}
            />
            <span className="muted field-hint">{DECISION_TEXT[deciding].hint}</span>
          </div>
        )}
      </ConfirmDialog>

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
  rejection: { at: string; reason: string | null } | null
}

/** Trạng thái khi đề xuất không còn chờ Finance duyệt. */
function StatusCallout({ status, approved, returnReason, rejection }: StatusCalloutProps) {
  if (status === 'Rejected' && rejection) {
    return (
      <div className="callout callout-danger">
        <XCircle size={20} aria-hidden="true" />
        <div className="callout-body">
          <strong>Rejected by finance</strong>
          <p className="muted">{formatDateTime(rejection.at)}</p>
          {rejection.reason && <p className="decision-note">“{rejection.reason}”</p>}
          <p>This request is closed. Its quotations can no longer be approved or sent again.</p>
        </div>
      </div>
    )
  }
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
