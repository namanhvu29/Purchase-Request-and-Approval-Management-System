import { RefreshCw } from 'lucide-react'
import { useEffect, useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { ApiError } from '../../api/client'
import { listQuotations, quoteProgress, type QuoteProgress, type QuotationSummary } from '../../api/quotations'
import { getRequestHistory, listRequests, type RequestSummary } from '../../api/requests'
import { FlashNotice, useFlashNotice } from '../../components/RequestInfo'
import { formatDateTime, formatMoney } from '../../utils/format'

const PAGE_SIZE = 20

/** Bộ lọc trên URL (`?status=`); không có tham số nghĩa là hàng chờ (QuotationSubmitted). */
const FILTERS = [
  { value: 'waiting', label: 'Waiting for approval', status: 'QuotationSubmitted' },
  { value: 'approved', label: 'Approved', status: 'QuoteApproved' },
  { value: 'returned', label: 'Returned to procurement', status: 'QuotationReturned' },
  { value: 'rejected', label: 'Rejected', status: 'Rejected' },
  { value: 'all', label: 'All', status: undefined },
] as const
type Filter = (typeof FILTERS)[number]['value']

const EMPTY_TEXT: Record<Filter, string> = {
  waiting: 'No quotations are waiting for finance approval.',
  approved: 'No quotations have been approved yet.',
  returned: 'No quotations have been returned to procurement.',
  rejected: 'No requests have been rejected by finance.',
  all: 'No quotations have been sent to finance yet.',
}

/** Nhãn trạng thái phía Finance; các bước sau đặt hàng chưa có giao diện nên dùng nhãn chung. */
const STATUS_TEXT: Record<string, { label: string; className: string }> = {
  QuotationSubmitted: { label: 'Waiting for approval', className: 'stage-waiting' },
  QuoteApproved: { label: 'Approved', className: 'stage-ready' },
  // Finance trả lại: chờ PO sửa và gửi lại; Finance chỉ xem.
  QuotationReturned: { label: 'Returned to procurement', className: 'status-returned' },
  // Finance chỉ thấy Rejected khi chính Finance từ chối báo giá (Approver từ chối thì không thấy).
  Rejected: { label: 'Rejected', className: 'status-rejected' },
  Ordered: { label: 'Ordered', className: 'stage-ready' },
  PartiallyReceived: { label: 'Partially received', className: 'stage-ready' },
  Received: { label: 'Received', className: 'stage-ready' },
  Closed: { label: 'Closed', className: 'stage-ready' },
}

interface Row {
  item: RequestSummary
  quotations: QuotationSummary[]
  progress: QuoteProgress
}

type LoadState =
  | { kind: 'loading' }
  | { kind: 'error'; message: string }
  | { kind: 'ready'; rows: Row[]; totalCount: number }

/**
 * Hàng chờ duyệt báo giá của Finance Officer: các đề xuất PO đã gửi bộ báo giá. Mỗi dòng có số báo giá,
 * tổng thấp nhất và người gửi; bấm một dòng để mở màn Review Quotations.
 */
export function QuoteQueuePage() {
  const navigate = useNavigate()
  const [searchParams, setSearchParams] = useSearchParams()
  const filterParam = searchParams.get('status')
  const filter = FILTERS.find((f) => f.value === filterParam) ?? FILTERS[0]
  const page = Math.max(1, Number.parseInt(searchParams.get('page') ?? '1', 10) || 1)

  const [state, setState] = useState<LoadState>({ kind: 'loading' })
  const [reloadKey, setReloadKey] = useState(0)
  const notice = useFlashNotice()

  useEffect(() => {
    const controller = new AbortController()
    const { signal } = controller
    setState({ kind: 'loading' })
    listRequests({ page, pageSize: PAGE_SIZE, status: filter.status }, signal)
      .then(async (data) => {
        // API danh sách không có số báo giá và người gửi, nên tải thêm cho từng dòng của trang hiện tại.
        const rows = await Promise.all(
          data.items.map(async (item) => {
            const [quotations, history] = await Promise.all([
              listQuotations(item.id, signal),
              getRequestHistory(item.id, signal),
            ])
            return { item, quotations, progress: quoteProgress(history) }
          }),
        )
        setState({ kind: 'ready', rows, totalCount: data.totalCount })
      })
      .catch((err: unknown) => {
        if (signal.aborted) return
        setState({ kind: 'error', message: err instanceof ApiError ? err.message : 'Could not load requests.' })
      })
    return () => controller.abort()
  }, [page, filter.status, reloadKey])

  function updateQuery(next: { filter?: Filter; page?: number }) {
    const params = new URLSearchParams(searchParams)
    if (next.filter !== undefined) {
      if (next.filter === 'waiting') params.delete('status')
      else params.set('status', next.filter)
      params.delete('page')
    }
    if (next.page !== undefined) {
      if (next.page > 1) params.set('page', String(next.page))
      else params.delete('page')
    }
    setSearchParams(params)
  }

  const isQueue = filter.value === 'waiting'
  const totalCount = state.kind === 'ready' ? state.totalCount : 0
  const totalPages = Math.max(1, Math.ceil(totalCount / PAGE_SIZE))

  return (
    <section>
      <div className="page-header">
        <div>
          <h2>Quotation Approval Queue</h2>
          <p className="muted">
            {isQueue
              ? 'Quotations sent by procurement. Open a request to check it against the budget and approve a quotation.'
              : 'Requests whose quotations were sent to finance, filtered by status.'}
          </p>
        </div>
      </div>

      <FlashNotice notice={notice} />

      <div className="toolbar">
        <label className="inline-field">
          <span>Status</span>
          <select value={filter.value} onChange={(e) => updateQuery({ filter: e.target.value as Filter })}>
            {FILTERS.map((f) => (
              <option key={f.value} value={f.value}>
                {f.label}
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

      {state.kind === 'ready' && state.rows.length === 0 && (
        <div className="empty-state">
          <p>{EMPTY_TEXT[filter.value]}</p>
        </div>
      )}

      {state.kind === 'ready' && state.rows.length > 0 && (
        <>
          <div className="table-wrap">
            <table className="data-table">
              <thead>
                <tr>
                  <th scope="col">Request</th>
                  <th scope="col">Requested by</th>
                  <th scope="col" className="num">Quotations</th>
                  <th scope="col" className="num">{isQueue ? 'Lowest total' : 'Total'}</th>
                  <th scope="col">Sent to finance</th>
                  {!isQueue && <th scope="col">Status</th>}
                </tr>
              </thead>
              <tbody>
                {state.rows.map(({ item, quotations, progress }) => {
                  const to = `/finance/quote-queue/${item.id}`
                  // Trang duyệt dùng bộ lọc này cho nút Back, để quay lại đúng trạng thái đang lọc.
                  const linkState = { queueSearch: searchParams.toString() }
                  const approved = quotations.find((q) => q.isSelected)
                  const total = approved
                    ? approved.grandTotal
                    : quotations.length > 0
                      ? Math.min(...quotations.map((q) => q.grandTotal))
                      : null
                  const status = STATUS_TEXT[item.status] ?? { label: item.status, className: '' }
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
                      <td>{item.requesterId}</td>
                      <td className="num">{quotations.length}</td>
                      <td className="num">
                        {total === null ? '—' : formatMoney(total)}
                        {approved && !isQueue && <div className="muted">{approved.supplierName}</div>}
                      </td>
                      <td>
                        {progress.submittedAt ? (
                          <>
                            {formatDateTime(progress.submittedAt)}
                            {progress.submittedBy && <div className="muted">by {progress.submittedBy}</div>}
                          </>
                        ) : (
                          '—'
                        )}
                      </td>
                      {!isQueue && (
                        <td>
                          <span className={`status-badge ${status.className}`}>{status.label}</span>
                        </td>
                      )}
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>

          <div className="pagination">
            <span className="muted">
              {totalCount} request{totalCount === 1 ? '' : 's'} · Page {page} of {totalPages}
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
