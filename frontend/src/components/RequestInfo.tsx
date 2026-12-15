import { useEffect, useState } from 'react'
import { useLocation, useNavigate } from 'react-router-dom'
import { ApiError } from '../api/client'
import {
  getRequest,
  getRequestHistory,
  isRequestStatus,
  STATUS_LABELS,
  type HistoryEvent,
  type RequestDetail,
  type RequestStatus,
} from '../api/requests'
import { formatDateTime } from '../utils/format'

// Các phần hiển thị một đề xuất, dùng chung cho trang chi tiết của Requester và trang duyệt của Approver.

type StatusLabels = Partial<Record<RequestStatus, string>>

/** Tên thao tác trong lịch sử (HistoryResponse.Action ở backend) hiển thị bằng tiếng Anh. */
const ACTION_LABELS: Record<string, string> = {
  Created: 'Created draft',
  ReasonEdited: 'Edited reason',
  CategoryChanged: 'Changed category',
  LinesReplaced: 'Updated items',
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
  QuotationsSubmitted: 'Quotations sent to finance',
  QuotationsResubmitted: 'Quotations sent to finance again',
  QuotationsReturned: 'Quotations returned by finance',
  QuotationsRejected: 'Quotations rejected by finance',
  BudgetConfirmed: 'Budget confirmed',
  QuoteApproved: 'Quotation approved',
}

export function statusLabel(status: string, labels?: StatusLabels): string {
  return isRequestStatus(status) ? (labels?.[status] ?? STATUS_LABELS[status]) : status
}

/** Ghi chú của Approver khi trả lại/từ chối: sự kiện gần nhất đưa đề xuất về trạng thái hiện tại. */
export function latestDecision(request: RequestDetail, history: HistoryEvent[]): HistoryEvent | undefined {
  if (request.status !== 'Returned' && request.status !== 'Rejected') return undefined
  return [...history].reverse().find((e) => e.toStatus === request.status && e.reason)
}

export type RequestLoadState =
  | { kind: 'loading' }
  | { kind: 'error'; status: number; message: string }
  | { kind: 'ready'; request: RequestDetail; history: HistoryEvent[] }

/** Tải đề xuất và lịch sử; `reload()` tải lại. */
export function useRequestWithHistory(id: string): [RequestLoadState, () => void] {
  const [state, setState] = useState<RequestLoadState>({ kind: 'loading' })
  const [reloadKey, setReloadKey] = useState(0)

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

  return [state, () => setReloadKey((k) => k + 1)]
}

/**
 * Thông báo một lần truyền qua `navigate(..., { state: { notice } })`.
 * Xóa khỏi history sau khi đọc để tải lại trang không hiện lại.
 */
export function useFlashNotice(): string | null {
  const location = useLocation()
  const navigate = useNavigate()
  const [notice] = useState<string | null>(
    () => (location.state as { notice?: string } | null)?.notice ?? null,
  )
  useEffect(() => {
    if ((location.state as { notice?: string } | null)?.notice) {
      navigate(location.pathname + location.search, { replace: true, state: null })
    }
  }, [location, navigate])
  return notice
}

export function FlashNotice({ notice }: { notice: string | null }) {
  if (!notice) return null
  return (
    <div className="notice success" role="status">
      <span>{notice}</span>
    </div>
  )
}

/** Thông báo lỗi tải đề xuất; backend trả 404 cho cả đề xuất không tồn tại lẫn không được xem. */
export function RequestLoadError({ state, onRetry }: { state: { status: number; message: string }; onRetry: () => void }) {
  const notFound = state.status === 404 || state.status === 400
  return (
    <>
      <h2>{notFound ? 'Request not found' : 'Could not load this request'}</h2>
      {notFound ? (
        <p className="muted">This request does not exist, was deleted, or you do not have access to it.</p>
      ) : (
        <div className="notice error" role="alert">
          <span>{state.message}</span>
          <button type="button" className="secondary" onClick={onRetry}>
            Try again
          </button>
        </div>
      )}
    </>
  )
}

export function RequestSummaryCard({ request, labels }: { request: RequestDetail; labels?: StatusLabels }) {
  return (
    <div className="detail-card">
      <h3>Reason for purchase</h3>
      <p className="reason-text">{request.reason}</p>

      <dl className="detail-grid">
        <div>
          <dt>Category</dt>
          <dd>{request.categoryName ?? '—'}</dd>
        </div>
        <div>
          <dt>Status</dt>
          <dd>{statusLabel(request.status, labels)}</dd>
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
  )
}

export function RequestItemsCard({ request }: { request: RequestDetail }) {
  const totalQuantity = request.lines.reduce((sum, line) => sum + line.quantity, 0)
  return (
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
  )
}

export function RequestHistoryCard({ history, labels }: { history: HistoryEvent[]; labels?: StatusLabels }) {
  return (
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
                    · {statusLabel(event.fromStatus, labels)} → {statusLabel(event.toStatus, labels)}
                  </>
                )}
              </div>
              {event.reason && <p className="timeline-note">“{event.reason}”</p>}
            </li>
          ))}
        </ol>
      )}
    </div>
  )
}
