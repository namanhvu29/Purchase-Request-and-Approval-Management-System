import { ArrowLeft, CheckCircle2, Clock, FileEdit, MessageSquareWarning, Pencil, Trash2, XCircle } from 'lucide-react'
import { useEffect, useState } from 'react'
import { Link, useLocation, useNavigate, useParams } from 'react-router-dom'
import { ApiError } from '../../api/client'
import {
  deleteDraft,
  getRequest,
  getRequestHistory,
  isRequestStatus,
  type HistoryEvent,
  type RequestDetail,
} from '../../api/requests'
import { ConfirmDialog } from '../../components/ConfirmDialog'
import { StatusBadge } from '../../components/StatusBadge'
import { formatDateTime } from '../../utils/format'
import { REQUESTER_LABELS } from './requesterStatus'

/** Tên thao tác trong lịch sử (HistoryResponse.Action ở backend) hiển thị bằng tiếng Anh. */
const ACTION_LABELS: Record<string, string> = {
  Created: 'Created draft',
  ReasonEdited: 'Edited reason',
  LineAdded: 'Added item',
  LineEdited: 'Edited item',
  LineDeleted: 'Removed item',
  Submitted: 'Submitted for approval',
  NeedApproved: 'Approved',
  Returned: 'Returned – Need change',
  Rejected: 'Rejected',
  Deleted: 'Deleted draft',
  QuotationAdded: 'Quotation added',
  QuotationDeleted: 'Quotation removed',
  BudgetConfirmed: 'Budget confirmed',
  QuoteApproved: 'Quotation approved',
}

/** Các bước sau khi gửi duyệt mà backend đã hỗ trợ; bước đặt hàng/nhận hàng chưa có API. */
const PROGRESS_STEPS: { action: string; label: string }[] = [
  { action: 'Submitted', label: 'Submitted' },
  { action: 'NeedApproved', label: 'Approved' },
  { action: 'QuoteApproved', label: 'Quotation approved' },
]

function statusLabel(status: string): string {
  return isRequestStatus(status) ? (REQUESTER_LABELS[status] ?? status) : status
}

type LoadState =
  | { kind: 'loading' }
  | { kind: 'error'; status: number; message: string }
  | { kind: 'ready'; request: RequestDetail; history: HistoryEvent[] }

/** Trang chi tiết một đề xuất của Requester: lý do đầy đủ, dòng hàng và lịch sử xử lý. */
export function RequestDetailPage() {
  const { id = '' } = useParams()
  const [state, setState] = useState<LoadState>({ kind: 'loading' })
  const [reloadKey, setReloadKey] = useState(0)
  const location = useLocation()
  const navigate = useNavigate()
  // Thông báo một lần từ trang sửa ("Changes saved."); xóa khỏi history để reload không hiện lại.
  const [notice] = useState<string | null>(
    () => (location.state as { notice?: string } | null)?.notice ?? null,
  )
  useEffect(() => {
    if ((location.state as { notice?: string } | null)?.notice) {
      navigate(location.pathname, { replace: true, state: null })
    }
  }, [location, navigate])

  useEffect(() => {
    const controller = new AbortController()
    setState({ kind: 'loading' })
    Promise.all([getRequest(id, controller.signal), getRequestHistory(id, controller.signal)])
      .then(([request, history]) => setState({ kind: 'ready', request, history }))
      .catch((err: unknown) => {
        if (controller.signal.aborted) return
        if (err instanceof ApiError) setState({ kind: 'error', status: err.status, message: err.message })
        else setState({ kind: 'error', status: 0, message: 'Could not load this request.' })
      })
    return () => controller.abort()
  }, [id, reloadKey])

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
    // Backend trả 404 cho cả đề xuất không tồn tại lẫn đề xuất không được phép xem.
    const notFound = state.status === 404 || state.status === 400
    return (
      <section>
        {backLink}
        <h2>{notFound ? 'Request not found' : 'Could not load this request'}</h2>
        {notFound ? (
          <p className="muted">This request does not exist, was deleted, or you do not have access to it.</p>
        ) : (
          <div className="notice error" role="alert">
            <span>{state.message}</span>
            <button type="button" className="secondary" onClick={() => setReloadKey((k) => k + 1)}>
              Try again
            </button>
          </div>
        )}
      </section>
    )
  }

  const { request, history } = state
  const totalQuantity = request.lines.reduce((sum, line) => sum + line.quantity, 0)
  // Ghi chú của Approver khi trả lại/từ chối: lấy sự kiện gần nhất đưa đề xuất về trạng thái hiện tại.
  const decision =
    request.status === 'Returned' || request.status === 'Rejected'
      ? [...history].reverse().find((e) => e.toStatus === request.status && e.reason)
      : undefined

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

      {notice && (
        <div className="notice success" role="status">
          <span>{notice}</span>
        </div>
      )}

      <StatusPanel request={request} history={history} decision={decision} />

      <div className="detail-card">
        <h3>Reason for purchase</h3>
        <p className="reason-text">{request.reason}</p>

        <dl className="detail-grid">
          <div>
            <dt>Status</dt>
            <dd>{statusLabel(request.status)}</dd>
          </div>
          <div>
            <dt>Requested by</dt>
            <dd>{request.requesterId}</dd>
          </div>
          <div>
            <dt>Created</dt>
            <dd>{formatDateTime(request.createdAtUtc)}</dd>
          </div>
          <div>
            <dt>Last updated</dt>
            <dd>{formatDateTime(request.updatedAtUtc)}</dd>
          </div>
          <div className="span-2">
            <dt>Request ID</dt>
            <dd className="mono">{request.id}</dd>
          </div>
        </dl>
      </div>

      <div className="detail-card">
        <h3>
          Items <span className="muted">({request.lines.length})</span>
        </h3>
        {request.lines.length === 0 ? (
          <p className="muted">No items yet.</p>
        ) : (
          <div className="table-wrap">
            <table className="data-table">
              <thead>
                <tr>
                  <th scope="col" className="num">
                    #
                  </th>
                  <th scope="col">Item name</th>
                  <th scope="col" className="num">
                    Quantity
                  </th>
                </tr>
              </thead>
              <tbody>
                {request.lines.map((line, index) => (
                  <tr key={line.id}>
                    <td className="num muted">{index + 1}</td>
                    <td className="wrap">{line.productName}</td>
                    <td className="num">{line.quantity.toLocaleString('en-US')}</td>
                  </tr>
                ))}
              </tbody>
              <tfoot>
                <tr>
                  <td />
                  <td>Total quantity</td>
                  <td className="num">{totalQuantity.toLocaleString('en-US')}</td>
                </tr>
              </tfoot>
            </table>
          </div>
        )}
      </div>

      <div className="detail-card">
        <h3>History</h3>
        {history.length === 0 ? (
          <p className="muted">No history recorded.</p>
        ) : (
          <ol className="timeline">
            {[...history].reverse().map((event, index) => (
              <li key={`${event.version}-${event.atUtc}-${index}`}>
                <div className="timeline-head">
                  <strong>{ACTION_LABELS[event.action] ?? event.action}</strong>
                  <span className="muted">{formatDateTime(event.atUtc)}</span>
                </div>
                <div className="muted">
                  by {event.actorId}
                  {event.fromStatus && event.fromStatus !== event.toStatus && (
                    <>
                      {' '}
                      · {statusLabel(event.fromStatus)} → {statusLabel(event.toStatus)}
                    </>
                  )}
                </div>
                {event.reason && <p className="timeline-note">“{event.reason}”</p>}
              </li>
            ))}
          </ol>
        )}
      </div>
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
