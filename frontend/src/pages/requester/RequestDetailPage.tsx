import { ArrowLeft, CheckCircle2, Clock, FileEdit, MessageSquareWarning, Pencil, Trash2, XCircle } from 'lucide-react'
import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { ApiError } from '../../api/client'
import { deleteDraft, type HistoryEvent, type RequestDetail } from '../../api/requests'
import { ConfirmDialog } from '../../components/ConfirmDialog'
import {
  FlashNotice,
  latestDecision,
  RequestHistoryCard,
  RequestItemsCard,
  RequestLoadError,
  RequestSummaryCard,
  useFlashNotice,
  useRequestWithHistory,
} from '../../components/RequestInfo'
import { StatusBadge } from '../../components/StatusBadge'
import { formatDateTime } from '../../utils/format'
import { REQUESTER_LABELS } from './requesterStatus'

/** Các bước sau khi gửi duyệt mà backend đã hỗ trợ; bước đặt hàng/nhận hàng chưa có API. */
const PROGRESS_STEPS: { action: string; label: string }[] = [
  { action: 'Submitted', label: 'Submitted' },
  { action: 'NeedApproved', label: 'Approved' },
  { action: 'QuoteApproved', label: 'Quotation approved' },
]

/** Trang chi tiết một đề xuất của Requester: lý do đầy đủ, dòng hàng, lịch sử và thao tác theo trạng thái. */
export function RequestDetailPage() {
  const { id = '' } = useParams()
  const [state, reload] = useRequestWithHistory(id)
  const notice = useFlashNotice()

  const backLink = (
    <Link to="/requester/requests" className="back-link">
      <ArrowLeft size={16} aria-hidden="true" />
      My Requests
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
          <h2>Request details</h2>
          <p className="muted">Created {formatDateTime(request.createdAtUtc)}</p>
        </div>
        <StatusBadge status={request.status} labels={REQUESTER_LABELS} />
      </div>

      <FlashNotice notice={notice} />
      <StatusPanel request={request} history={history} decision={latestDecision(request, history)} />
      <RequestSummaryCard request={request} labels={REQUESTER_LABELS} />
      <RequestItemsCard request={request} />
      <RequestHistoryCard history={history} labels={REQUESTER_LABELS} />
    </section>
  )
}

interface StatusPanelProps {
  request: RequestDetail
  history: HistoryEvent[]
  decision?: HistoryEvent
}

/** Khung theo trạng thái: giải thích bước hiện tại và thao tác Requester được phép làm. */
function StatusPanel({ request, history, decision }: StatusPanelProps) {
  const editLink = `/requester/requests/${request.id}/edit`

  switch (request.status) {
    case 'Draft':
      return (
        <div className="callout callout-info">
          <FileEdit size={20} aria-hidden="true" />
          <div className="callout-body">
            <strong>Draft – not sent yet</strong>
            <p>Continue editing to change, submit, or delete this draft.</p>
          </div>
          <DraftActions request={request} editLink={editLink} />
        </div>
      )

    case 'Submitted':
      return (
        <div className="callout callout-info">
          <Clock size={20} aria-hidden="true" />
          <div className="callout-body">
            <strong>Waiting for approval</strong>
            <p>The approver is reviewing this request. You cannot make changes while it is waiting.</p>
          </div>
        </div>
      )

    case 'Returned':
      return (
        <div className="callout callout-warning">
          <MessageSquareWarning size={20} aria-hidden="true" />
          <div className="callout-body">
            <strong>Returned – Need change</strong>
            {decision && (
              <span className="muted">
                {' '}
                · by {decision.actorId}, {formatDateTime(decision.atUtc)}
              </span>
            )}
            {decision?.reason && <p className="decision-note">“{decision.reason}”</p>}
            <p>Update the request based on the approver’s note, then resubmit it.</p>
          </div>
          <Link to={editLink} className="button-link">
            <Pencil size={16} aria-hidden="true" />
            Edit and resubmit
          </Link>
        </div>
      )

    case 'Rejected':
      return (
        <div className="callout callout-danger">
          <XCircle size={20} aria-hidden="true" />
          <div className="callout-body">
            <strong>Rejected</strong>
            {decision && (
              <span className="muted">
                {' '}
                · by {decision.actorId}, {formatDateTime(decision.atUtc)}
              </span>
            )}
            {decision?.reason && <p className="decision-note">“{decision.reason}”</p>}
            <p>This request is closed. No further action is possible.</p>
          </div>
        </div>
      )

    case 'NeedApproved':
    case 'QuoteApproved':
      return <ApprovedProgress request={request} history={history} />

    default:
      return null
  }
}

/** Tiến độ sau khi được duyệt: Requester chỉ xem, không có thao tác. */
function ApprovedProgress({ request, history }: { request: RequestDetail; history: HistoryEvent[] }) {
  const currentIndex = request.status === 'QuoteApproved' ? 2 : 1
  const lastAt = (action: string) => [...history].reverse().find((e) => e.action === action)?.atUtc
  const next =
    request.status === 'QuoteApproved'
      ? 'A supplier quotation has been approved. The next step is placing the purchase order.'
      : 'The procurement team is now collecting supplier quotations.'

  return (
    <div className="callout callout-success progress-callout">
      <CheckCircle2 size={20} aria-hidden="true" />
      <div className="callout-body">
        <strong>Approved</strong>
        <p>{next}</p>
        <ol className="progress-steps" aria-label="Request progress">
          {PROGRESS_STEPS.map((step, index) => {
            const at = lastAt(step.action)
            const state = index < currentIndex ? 'done' : index === currentIndex ? 'current' : 'todo'
            return (
              <li key={step.action} className={`step-${state}`} aria-current={state === 'current' ? 'step' : undefined}>
                <span className="step-dot" aria-hidden="true" />
                <span className="step-label">{step.label}</span>
                <span className="step-time muted">{at ? formatDateTime(at) : 'Pending'}</span>
              </li>
            )
          })}
        </ol>
      </div>
    </div>
  )
}

/** Nút của bản nháp: sửa tiếp, hoặc xóa ngay tại trang chi tiết (có hỏi xác nhận). */
function DraftActions({ request, editLink }: { request: RequestDetail; editLink: string }) {
  const navigate = useNavigate()
  const [confirmOpen, setConfirmOpen] = useState(false)
  const [deleting, setDeleting] = useState(false)
  const [error, setError] = useState<string | null>(null)

  async function handleDelete() {
    setConfirmOpen(false)
    setDeleting(true)
    setError(null)
    try {
      await deleteDraft(request.id, request.version)
      navigate('/requester/requests', { state: { notice: 'Draft deleted.' } })
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not delete the draft.')
      setDeleting(false)
    }
  }

  return (
    <div className="callout-actions">
      <div className="callout-buttons">
        <button
          type="button"
          className="danger-outline icon-text"
          onClick={() => setConfirmOpen(true)}
          disabled={deleting}
        >
          <Trash2 size={16} aria-hidden="true" />
          {deleting ? 'Deleting…' : 'Delete'}
        </button>
        <Link to={editLink} className="button-link">
          <Pencil size={16} aria-hidden="true" />
          Continue editing
        </Link>
      </div>
      {error && (
        <span className="error" role="alert">
          {error}
        </span>
      )}
      <ConfirmDialog
        open={confirmOpen}
        title="Delete this draft?"
        confirmLabel="Yes, delete draft"
        danger
        onConfirm={() => void handleDelete()}
        onCancel={() => setConfirmOpen(false)}
      >
        <p>Are you sure you want to delete this draft?</p>
        <p className="muted">It will be removed from your requests. This cannot be undone.</p>
      </ConfirmDialog>
    </div>
  )
}
