import { RefreshCw } from 'lucide-react'
import { useEffect, useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { ApiError } from '../../api/client'
import { listRequests, type PagedResult, type RequestSummary } from '../../api/requests'
import { useAuth } from '../../auth/AuthContext'
import { FlashNotice, useFlashNotice } from '../../components/RequestInfo'
import { StatusBadge } from '../../components/StatusBadge'
import { formatDateTime } from '../../utils/format'
import { APPROVER_LABELS, APPROVER_STYLE_AS, APPROVER_STATUSES, isApproverStatus } from './approverStatus'

const PAGE_SIZE = 20
/** Giá trị `status` trên URL để xem mọi trạng thái; không có `status` nghĩa là hàng chờ (Submitted). */
const ALL = 'all'

type LoadState =
  | { kind: 'loading' }
  | { kind: 'error'; message: string }
  | { kind: 'ready'; data: PagedResult<RequestSummary> }

/** Hàng chờ duyệt nhu cầu của Approver; lọc trạng thái để xem lại các đề xuất đã quyết định. */
export function NeedQueuePage() {
  const { user } = useAuth()
  const navigate = useNavigate()
  const notice = useFlashNotice()
  const [searchParams, setSearchParams] = useSearchParams()
  const statusParam = searchParams.get('status')
  const status = statusParam === ALL ? undefined : statusParam && isApproverStatus(statusParam) ? statusParam : 'Submitted'
  const selectValue = statusParam === ALL ? ALL : status ?? 'Submitted'
  const page = Math.max(1, Number.parseInt(searchParams.get('page') ?? '1', 10) || 1)

  const [state, setState] = useState<LoadState>({ kind: 'loading' })
  const [reloadKey, setReloadKey] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    setState({ kind: 'loading' })
    listRequests({ page, pageSize: PAGE_SIZE, status }, controller.signal)
      .then((data) => setState({ kind: 'ready', data }))
      .catch((err: unknown) => {
        if (controller.signal.aborted) return
        setState({ kind: 'error', message: err instanceof ApiError ? err.message : 'Could not load requests.' })
      })
    return () => controller.abort()
  }, [page, status, reloadKey])

  function updateQuery(next: { status?: string; page?: number }) {
    const params = new URLSearchParams(searchParams)
    if (next.status !== undefined) {
      if (next.status === 'Submitted') params.delete('status')
      else params.set('status', next.status)
      params.delete('page')
    }
    if (next.page !== undefined) {
      if (next.page > 1) params.set('page', String(next.page))
      else params.delete('page')
    }
    setSearchParams(params)
  }

  const isQueue = status === 'Submitted'
  const totalPages =
    state.kind === 'ready' ? Math.max(1, Math.ceil(state.data.totalCount / state.data.pageSize)) : 1
  // Approver không thấy bản nháp của người khác, nhưng vẫn thấy bản nháp của chính mình; ẩn khỏi hàng chờ.
  const items = state.kind === 'ready' ? state.data.items.filter((i) => i.status !== 'Draft') : []

  return (
    <section>
      <div className="page-header">
        <div>
          <h2>Need Approval Queue</h2>
          <p className="muted">
            {isQueue
              ? 'Requests waiting for your decision. Open one to approve, return, or reject it.'
              : 'Requests you can review, filtered by status.'}
          </p>
        </div>
      </div>

      <FlashNotice notice={notice} />

      <div className="toolbar">
        <label className="inline-field">
          <span>Status</span>
          <select value={selectValue} onChange={(e) => updateQuery({ status: e.target.value })}>
            {APPROVER_STATUSES.map((s) => (
              <option key={s} value={s}>
                {APPROVER_LABELS[s]}
              </option>
            ))}
            <option value={ALL}>All statuses</option>
          </select>
        </label>
        <button
          type="button"
          className="secondary icon-text"
          onClick={() => setReloadKey((k) => k + 1)}
          disabled={state.kind === 'loading'}
        >
          <RefreshCw size={16} aria-hidden="true" />
          Refresh
        </button>
      </div>

      {state.kind === 'loading' && <p className="muted">Loading requests…</p>}

      {state.kind === 'error' && (
        <div className="notice error" role="alert">
          <span>{state.message}</span>
          <button type="button" className="secondary" onClick={() => setReloadKey((k) => k + 1)}>
            Try again
          </button>
        </div>
      )}

      {state.kind === 'ready' && items.length === 0 && (
        <div className="empty-state">
          <p>
            {isQueue
              ? 'No requests are waiting for approval.'
              : status
                ? `No requests with status “${APPROVER_LABELS[status]}”.`
                : 'No requests yet.'}
          </p>
        </div>
      )}

      {state.kind === 'ready' && items.length > 0 && (
        <>
          <div className="table-wrap">
            <table className="data-table">
              <thead>
                <tr>
                  <th scope="col">Request</th>
                  <th scope="col">Requested by</th>
                  <th scope="col">Status</th>
                  <th scope="col">{isQueue ? 'Submitted' : 'Last updated'}</th>
                </tr>
              </thead>
              <tbody>
                {items.map((item) => {
                  const own = item.requesterId === user?.username
                  const to = `/approver/need-queue/${item.id}`
                  // Trang duyệt dùng bộ lọc này cho nút Back, để quay lại đúng trạng thái đang lọc.
                  const linkState = { queueSearch: searchParams.toString() }
                  return (
                    <tr
                      key={item.id}
                      className="clickable-row"
                      onClick={(e) => {
                        if ((e.target as HTMLElement).closest('a')) return
                        navigate(to, { state: linkState })
                      }}
                    >
                      <td className="reason-cell">
                        <Link to={to} state={linkState} className="clamp-2" title={item.reason}>
                          {item.reason}
                        </Link>
                      </td>
                      <td>
                        {item.requesterId}
                        {own && <span className="muted"> (you)</span>}
                      </td>
                      <td>
                        <StatusBadge status={item.status} labels={APPROVER_LABELS} styleAs={APPROVER_STYLE_AS} />
                      </td>
                      <td>{formatDateTime(item.updatedAtUtc)}</td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>

          <div className="pagination">
            <span className="muted">
              {state.data.totalCount} request{state.data.totalCount === 1 ? '' : 's'} · Page {page} of{' '}
              {totalPages}
            </span>
            <div className="pagination-buttons">
              <button
                type="button"
                className="secondary"
                disabled={page <= 1}
                onClick={() => updateQuery({ page: page - 1 })}
              >
                Previous
              </button>
              <button
                type="button"
                className="secondary"
                disabled={page >= totalPages}
                onClick={() => updateQuery({ page: page + 1 })}
              >
                Next
              </button>
            </div>
          </div>
        </>
      )}
    </section>
  )
}
