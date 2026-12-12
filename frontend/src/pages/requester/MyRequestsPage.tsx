import { FilePlus, RefreshCw } from 'lucide-react'
import { useEffect, useState } from 'react'
import { Link, useLocation, useNavigate, useSearchParams } from 'react-router-dom'
import { ApiError } from '../../api/client'
import {
  listRequests,
  type PagedResult,
  type RequestSummary,
} from '../../api/requests'
import { StatusBadge } from '../../components/StatusBadge'
import { formatDateTime } from '../../utils/format'
import { isRequesterStatus, REQUESTER_LABELS, REQUESTER_STATUSES } from './requesterStatus'

const PAGE_SIZE = 20

type LoadState =
  | { kind: 'loading' }
  | { kind: 'error'; message: string }
  | { kind: 'ready'; data: PagedResult<RequestSummary> }

/** Danh sách đề xuất của Requester. Bộ lọc và trang lưu trên URL để reload/quay lại vẫn giữ. */
export function MyRequestsPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const statusParam = searchParams.get('status') ?? ''
  const status = isRequesterStatus(statusParam) ? statusParam : undefined
  const page = Math.max(1, Number.parseInt(searchParams.get('page') ?? '1', 10) || 1)

  const [state, setState] = useState<LoadState>({ kind: 'loading' })
  const location = useLocation()
  const navigate = useNavigate()
  // Thông báo một lần từ trang khác (ví dụ "Draft saved."); xóa khỏi history để reload không hiện lại.
  const [notice] = useState<string | null>(
    () => (location.state as { notice?: string } | null)?.notice ?? null,
  )
  useEffect(() => {
    if ((location.state as { notice?: string } | null)?.notice) {
      navigate(location.pathname + location.search, { replace: true, state: null })
    }
  }, [location, navigate])
  const [reloadKey, setReloadKey] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    setState({ kind: 'loading' })
    listRequests({ page, pageSize: PAGE_SIZE, status }, controller.signal)
      .then((data) => setState({ kind: 'ready', data }))
      .catch((err: unknown) => {
        if (controller.signal.aborted) return
        const message = err instanceof ApiError ? err.message : 'Could not load requests.'
        setState({ kind: 'error', message })
      })
    return () => controller.abort()
  }, [page, status, reloadKey])

  function updateQuery(next: { status?: string; page?: number }) {
    const params = new URLSearchParams(searchParams)
    if (next.status !== undefined) {
      if (next.status) params.set('status', next.status)
      else params.delete('status')
      params.delete('page')
    }
    if (next.page !== undefined) {
      if (next.page > 1) params.set('page', String(next.page))
      else params.delete('page')
    }
    setSearchParams(params)
  }

  const totalPages =
    state.kind === 'ready' ? Math.max(1, Math.ceil(state.data.totalCount / state.data.pageSize)) : 1

  return (
    <section>
      <div className="page-header">
        <div>
          <h2>My Requests</h2>
          <p className="muted">Purchase requests you have created, newest first.</p>
        </div>
        <Link to="/requester/requests/new" className="button-link">
          <FilePlus size={18} aria-hidden="true" />
          New Request
        </Link>
      </div>

      {notice && (
        <div className="notice success" role="status">
          <span>{notice}</span>
        </div>
      )}

      <div className="toolbar">
        <label className="inline-field">
          <span>Status</span>
          <select value={status ?? ''} onChange={(e) => updateQuery({ status: e.target.value })}>
            <option value="">All statuses</option>
            {REQUESTER_STATUSES.map((s) => (
              <option key={s} value={s}>
                {REQUESTER_LABELS[s]}
              </option>
            ))}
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

      {state.kind === 'ready' && state.data.items.length === 0 && (
        <div className="empty-state">
          {status ? (
            <p>No requests with status “{REQUESTER_LABELS[status]}”.</p>
          ) : (
            <>
              <p>You have not created any purchase requests yet.</p>
              <Link to="/requester/requests/new">
                Create your first request
              </Link>
            </>
          )}
        </div>
      )}

      {state.kind === 'ready' && state.data.items.length > 0 && (
        <>
          <div className="table-wrap">
            <table className="data-table">
              <thead>
                <tr>
                  <th scope="col">Request</th>
                  <th scope="col">Status</th>
                  <th scope="col">Last updated</th>
                </tr>
              </thead>
              <tbody>
                {state.data.items.map((item) => (
                  <tr
                    key={item.id}
                    className="clickable-row"
                    onClick={(e) => {
                      // Bấm vào bất kỳ đâu trên dòng cũng mở chi tiết; link bên trong dùng cho bàn phím.
                      if ((e.target as HTMLElement).closest('a')) return
                      navigate(`/requester/requests/${item.id}`)
                    }}
                  >
                    <td className="reason-cell">
                      <Link to={`/requester/requests/${item.id}`} className="clamp-2" title={item.reason}>
                        {item.reason}
                      </Link>
                    </td>
                    <td>
                      <StatusBadge status={item.status} labels={REQUESTER_LABELS} />
                    </td>
                    <td>{formatDateTime(item.updatedAtUtc)}</td>
                  </tr>
                ))}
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
