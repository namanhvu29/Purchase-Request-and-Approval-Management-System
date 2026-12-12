import { FilePlus, RefreshCw } from 'lucide-react'
import { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { ApiError } from '../../api/client'
import {
  listRequests,
  type PagedResult,
  type RequestStatus,
  type RequestSummary,
} from '../../api/requests'
import { StatusBadge } from '../../components/StatusBadge'

const PAGE_SIZE = 20

// Requester chỉ gửi đề xuất về nhu cầu cho Approver; phần báo giá do Procurement Officer gửi.
// Vì vậy bộ lọc chỉ có các trạng thái của bước duyệt nhu cầu.
const REQUESTER_STATUSES = ['Draft', 'Submitted', 'Returned', 'NeedApproved', 'Rejected'] as const
type RequesterStatus = (typeof REQUESTER_STATUSES)[number]

const REQUESTER_LABELS: Partial<Record<RequestStatus, string>> = {
  Draft: 'Draft',
  Submitted: 'Submitted',
  Returned: 'Returned – Need change',
  NeedApproved: 'Approved',
  Rejected: 'Rejected',
}

function isRequesterStatus(value: string): value is RequesterStatus {
  return (REQUESTER_STATUSES as readonly string[]).includes(value)
}

const dateFormat = new Intl.DateTimeFormat('en-GB', { dateStyle: 'medium', timeStyle: 'short' })

function formatDate(value: string): string {
  const date = new Date(value)
  return Number.isNaN(date.getTime()) ? value : dateFormat.format(date)
}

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
                  <th scope="col">Reason</th>
                  <th scope="col">Status</th>
                  <th scope="col">Created</th>
                  <th scope="col">Last updated</th>
                </tr>
              </thead>
              <tbody>
                {state.data.items.map((item) => (
                  <tr key={item.id}>
                    <td className="reason-cell" title={item.reason}>
                      {item.reason}
                    </td>
                    <td>
                      <StatusBadge status={item.status} labels={REQUESTER_LABELS} />
                    </td>
                    <td>{formatDate(item.createdAtUtc)}</td>
                    <td>{formatDate(item.updatedAtUtc)}</td>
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
