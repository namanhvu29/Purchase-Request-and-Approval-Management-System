import { ArrowLeft, CheckCircle2, Clock, Info, MessageSquareWarning, Undo2, XCircle } from 'lucide-react'
import { useState } from 'react'
import { Link, useLocation, useNavigate, useParams } from 'react-router-dom'
import { ApiError } from '../../api/client'
import {
  approveNeed,
  decideRequest,
  REASON_MAX_LENGTH,
  type HistoryEvent,
  type RequestDetail,
} from '../../api/requests'
import { useAuth } from '../../auth/AuthContext'
import { ConfirmDialog } from '../../components/ConfirmDialog'
import {
  RequestHistoryCard,
  RequestItemsCard,
  RequestLoadError,
  RequestSummaryCard,
  useRequestWithHistory,
} from '../../components/RequestInfo'
import { StatusBadge } from '../../components/StatusBadge'
import { formatDateTime } from '../../utils/format'
import { APPROVER_LABELS, APPROVER_STYLE_AS } from './approverStatus'

type Decision = 'approve' | 'return' | 'reject'

const QUEUE_PATH = '/approver/need-queue'

/** Đường dẫn về hàng chờ, giữ bộ lọc (status, page) hàng chờ truyền sang khi mở đề xuất. */
function useQueuePath(): string {
  const location = useLocation()
  const search = (location.state as { queueSearch?: string } | null)?.queueSearch
  return search ? `${QUEUE_PATH}?${search}` : QUEUE_PATH
}

/** Trang xem và quyết định một đề xuất trong hàng chờ duyệt nhu cầu. */
export function NeedReviewPage() {
  const { id = '' } = useParams()
  const [state, reload] = useRequestWithHistory(id)
  const queuePath = useQueuePath()

  const backLink = (
    <Link to={queuePath} className="back-link">
      <ArrowLeft size={16} aria-hidden="true" />
      Need Approval Queue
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

  const { request, history } = state

  return (
    <section className="detail-page">
      {backLink}

      <div className="page-header">
        <div>
          <h2>Review request</h2>
          <p className="muted">
            Requested by {request.requesterId} · Created {formatDateTime(request.createdAtUtc)}
          </p>
        </div>
        <StatusBadge status={request.status} labels={APPROVER_LABELS} styleAs={APPROVER_STYLE_AS} />
      </div>

      <DecisionPanel request={request} history={history} onReload={reload} />
      <RequestSummaryCard request={request} labels={APPROVER_LABELS} />
      <RequestItemsCard request={request} />
      <RequestHistoryCard history={history} labels={APPROVER_LABELS} />
    </section>
  )
}

interface DecisionPanelProps {
  request: RequestDetail
  history: HistoryEvent[]
  onReload: () => void
}

/** Khung quyết định: chỉ hiện nút khi đề xuất đang chờ duyệt và không phải do chính Approver lập. */
function DecisionPanel({ request, history, onReload }: DecisionPanelProps) {
  const { user } = useAuth()
  const lastEvent = [...history].reverse().find((e) => e.toStatus === request.status && e.action === request.status)
  const decidedBy = lastEvent ? ` by ${lastEvent.actorId}, ${formatDateTime(lastEvent.atUtc)}` : ''

  if (request.status === 'Submitted') {
    if (request.requesterId === user?.username) {
      return (
        <div className="callout callout-info">
          <Info size={20} aria-hidden="true" />
          <div className="callout-body">
            <strong>You created this request</strong>
            <p>You cannot approve your own request. Another approver must review it.</p>
          </div>
        </div>
      )
    }
    return <DecisionActions request={request} onReload={onReload} />
  }

  switch (request.status) {
    case 'NeedApproved':
    case 'QuotationSubmitted':
    case 'QuotationReturned': {
      const needEvent = [...history].reverse().find((e) => e.action === 'NeedApproved')
      const approvedBy = needEvent ? ` by ${needEvent.actorId}, ${formatDateTime(needEvent.atUtc)}` : ''
      return (
        <div className="callout callout-success">
          <CheckCircle2 size={20} aria-hidden="true" />
          <div className="callout-body">
            <strong>Approved</strong>
            <span className="muted">{approvedBy}</span>
            <p>
              {request.status === 'QuotationSubmitted'
                ? 'The procurement team has sent quotations to finance for approval.'
                : 'The procurement team is collecting supplier quotations.'}
            </p>
          </div>
        </div>
      )
    }
    case 'Returned':
      return (
        <div className="callout callout-warning">
          <MessageSquareWarning size={20} aria-hidden="true" />
          <div className="callout-body">
            <strong>Returned to the requester</strong>
            <span className="muted">{decidedBy}</span>
            {lastEvent?.reason && <p className="decision-note">“{lastEvent.reason}”</p>}
            <p>Waiting for the requester to update and resubmit it.</p>
          </div>
        </div>
      )
    case 'Rejected':
      return (
        <div className="callout callout-danger">
          <XCircle size={20} aria-hidden="true" />
          <div className="callout-body">
            <strong>Rejected</strong>
            <span className="muted">{decidedBy}</span>
            {lastEvent?.reason && <p className="decision-note">“{lastEvent.reason}”</p>}
            <p>This request is closed.</p>
          </div>
        </div>
      )
    case 'QuoteApproved':
    case 'Ordered':
    case 'PartiallyReceived':
    case 'Received':
    case 'Closed':
      return (
        <div className="callout callout-success">
          <CheckCircle2 size={20} aria-hidden="true" />
          <div className="callout-body">
            <strong>Approved</strong>
            <p>The need was approved. Finance has approved its quotation.</p>
          </div>
        </div>
      )
    default:
      return null
  }
}

const DECISION_TEXT: Record<Decision, { title: string; confirm: string; notice: string }> = {
  approve: {
    title: 'Approve this request?',
    confirm: 'Yes, approve',
    notice: 'Request approved.',
  },
  return: {
    title: 'Return this request for changes?',
    confirm: 'Return request',
    notice: 'Request returned to the requester.',
  },
  reject: {
    title: 'Reject this request?',
    confirm: 'Reject request',
    notice: 'Request rejected.',
  },
}

/** Ba nút Approve / Return / Reject, mỗi nút mở hộp thoại xác nhận. Return và Reject bắt buộc ghi lý do. */
function DecisionActions({ request, onReload }: { request: RequestDetail; onReload: () => void }) {
  const navigate = useNavigate()
  const queuePath = useQueuePath()
  const [open, setOpen] = useState<Decision | null>(null)
  const [note, setNote] = useState('')
  const [busy, setBusy] = useState<Decision | null>(null)
  const [error, setError] = useState<{ message: string; conflict: boolean } | null>(null)

  const needsNote = open === 'return' || open === 'reject'
  const trimmedNote = note.trim()

  function openDialog(decision: Decision) {
    setNote('')
    setError(null)
    setOpen(decision)
  }

  async function confirm() {
    if (!open || busy) return
    const decision = open
    if (decision !== 'approve' && !trimmedNote) return
    setOpen(null)
    setBusy(decision)
    setError(null)
    try {
      if (decision === 'approve') await approveNeed(request.id, request.version)
      else await decideRequest(request.id, decision, trimmedNote, request.version)
      navigate(queuePath, { state: { notice: DECISION_TEXT[decision].notice } })
    } catch (err) {
      const conflict = err instanceof ApiError && err.status === 409
      setError({
        message: conflict
          ? 'This request was changed or already decided by someone else. Reload to see its current state.'
          : err instanceof ApiError
            ? err.message
            : 'Could not save your decision.',
        conflict,
      })
      setBusy(null)
    }
  }

  return (
    <div className="decision-card">
      <div className="decision-head">
        <Clock size={20} aria-hidden="true" />
        <div>
          <strong>Waiting for your decision</strong>
          <p className="muted">
            Check the reason and items below, then approve the need, return it for changes, or reject it.
          </p>
        </div>
      </div>

      {error && (
        <div className="notice error" role="alert">
          <span>{error.message}</span>
          {error.conflict && (
            <button type="button" className="secondary" onClick={onReload}>
              Reload
            </button>
          )}
        </div>
      )}

      <div className="decision-buttons">
        <button type="button" className="danger-outline icon-text" onClick={() => openDialog('reject')} disabled={busy !== null}>
          <XCircle size={16} aria-hidden="true" />
          {busy === 'reject' ? 'Rejecting…' : 'Reject'}
        </button>
        <button type="button" className="warning-outline icon-text" onClick={() => openDialog('return')} disabled={busy !== null}>
          <Undo2 size={16} aria-hidden="true" />
          {busy === 'return' ? 'Returning…' : 'Return for changes'}
        </button>
        <button type="button" className="success icon-text" onClick={() => openDialog('approve')} disabled={busy !== null}>
          <CheckCircle2 size={16} aria-hidden="true" />
          {busy === 'approve' ? 'Approving…' : 'Approve'}
        </button>
      </div>

      <ConfirmDialog
        open={open !== null}
        title={open ? DECISION_TEXT[open].title : ''}
        confirmLabel={open ? DECISION_TEXT[open].confirm : ''}
        danger={open === 'reject'}
        confirmDisabled={needsNote && (!trimmedNote || trimmedNote.length > REASON_MAX_LENGTH)}
        onConfirm={() => void confirm()}
        onCancel={() => setOpen(null)}
      >
        {open === 'approve' && (
          <>
            <p>Are you sure you want to approve this need?</p>
            <p className="muted">The request will move to the procurement team for supplier quotations.</p>
          </>
        )}
        {needsNote && (
          <div className="field">
            <label htmlFor="decision-note">
              {open === 'return' ? 'What should the requester change?' : 'Reason for rejecting'}{' '}
              <span className="required">*</span>
            </label>
            <textarea
              id="decision-note"
              rows={3}
              value={note}
              onChange={(e) => setNote(e.target.value)}
              maxLength={REASON_MAX_LENGTH}
              placeholder={open === 'return' ? 'e.g. Please reduce the quantity to 10' : 'e.g. This purchase is not needed this month'}
            />
            <span className="muted field-hint">
              {open === 'return'
                ? 'The requester will see this note and can edit and resubmit the request.'
                : 'Rejection is final. The requester cannot resubmit this request.'}
            </span>
          </div>
        )}
      </ConfirmDialog>
    </div>
  )
}
