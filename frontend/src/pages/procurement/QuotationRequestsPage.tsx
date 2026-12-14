import { RefreshCw } from 'lucide-react'
import { useEffect, useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { ApiError } from '../../api/client'
import { hasPurchaseOrder } from '../../api/orders'
import { canEditQuotations, MIN_QUOTATIONS, quoteProgress, type QuoteProgress } from '../../api/quotations'
import { getRequestHistory, listRequests, type PagedResult, type RequestSummary } from '../../api/requests'
import { FlashNotice, useFlashNotice } from '../../components/RequestInfo'

const PAGE_SIZE = 20

/**
 * Tiến độ báo giá: khi PO còn nhập được (NeedApproved/QuotationReturned) thì theo số báo giá;
 * sau đó là đã gửi Finance, bị Finance trả lại, hoặc đã duyệt.
 */
type Progress = 'not-started' | 'in-progress' | 'ready' | 'returned' | 'rejected' | 'sent' | 'approved' | 'ordered'

/** Bộ lọc "Quotation progress" trên URL (`?progress=`); không có tham số nghĩa là All. */
const FILTERS: { value: Progress | 'all'; label: string }[] = [
  { value: 'all', label: 'All' },
  { value: 'not-started', label: 'Not started' },
  { value: 'in-progress', label: 'In progress' },
  { value: 'ready', label: 'Ready to compare' },
  { value: 'returned', label: 'Returned by finance' },
  { value: 'rejected', label: 'Rejected by finance' },
  { value: 'sent', label: 'Sent to finance' },
  { value: 'approved', label: 'Quotation approved' },
  { value: 'ordered', label: 'Order created' },
]
type Filter = (typeof FILTERS)[number]['value']

const EMPTY_TEXT: Record<Filter, string> = {
  all: 'No approved requests yet.',
  'not-started': 'No requests are waiting for their first quotation.',
  'in-progress': 'No requests have only one quotation.',
  ready: 'No requests have enough quotations to compare yet.',
  returned: 'No quotations have been returned by finance.',
  rejected: 'No quotations have been rejected by finance.',
  sent: 'No quotations are waiting for finance.',
  approved: 'No quotations have been approved yet.',
  ordered: 'No purchase orders have been created yet.',
}

interface Row {
  item: RequestSummary
  progress: QuoteProgress
}

type LoadState = { kind: 'loading' } | { kind: 'error'; message: string } | { kind: 'ready'; rows: Row[] }

/** 0 báo giá: chưa bắt đầu; 1: đang nhập; từ 2 (tối đa 3): đủ để so sánh. Bị trả lại thì ưu tiên báo "Returned". */
function progressOf(row: Row): Progress | null {
  const { status } = row.item
  if (status === 'QuotationSubmitted') return 'sent'
  if (status === 'QuoteApproved') return 'approved'
  if (status === 'QuotationReturned') return 'returned'
  if (status === 'Rejected' && row.progress.rejectedAt) return 'rejected'
  if (hasPurchaseOrder(status)) return 'ordered'
  if (!canEditQuotations(status)) return null
  const count = row.progress.quotationCount
  if (count === 0) return 'not-started'
  return count < MIN_QUOTATIONS ? 'in-progress' : 'ready'
}

/**
 * Tải mọi đề xuất Procurement Officer xem được (từ NeedApproved) kèm lịch sử, vì bộ lọc
 * theo số báo giá phải làm ở client: API danh sách chưa có số báo giá.
 */
async function loadRows(signal: AbortSignal): Promise<Row[]> {
  const items: RequestSummary[] = []
  for (let page = 1; ; page++) {
    const data: PagedResult<RequestSummary> = await listRequests({ page, pageSize: 100 }, signal)
    items.push(...data.items)
    if (items.length >= data.totalCount || data.items.length === 0) break
  }
  return Promise.all(
    items.map(async (item) => ({ item, progress: quoteProgress(await getRequestHistory(item.id, signal)) })),
  )
}

/** Danh sách đề xuất đã duyệt nhu cầu; Procurement Officer chọn một đề xuất để nhập báo giá. */
export function QuotationRequestsPage() {
  const navigate = useNavigate()
  const notice = useFlashNotice()
  const [searchParams, setSearchParams] = useSearchParams()
  const filterParam = searchParams.get('progress')
  const filter: Filter = FILTERS.find((f) => f.value === filterParam)?.value ?? 'all'
  const page = Math.max(1, Number.parseInt(searchParams.get('page') ?? '1', 10) || 1)

  const [state, setState] = useState<LoadState>({ kind: 'loading' })
  const [reloadKey, setReloadKey] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    setState({ kind: 'loading' })
    loadRows(controller.signal)
      .then((rows) => setState({ kind: 'ready', rows }))
      .catch((err: unknown) => {
        if (controller.signal.aborted) return
        setState({ kind: 'error', message: err instanceof ApiError ? err.message : 'Could not load requests.' })
      })
    return () => controller.abort()
  }, [reloadKey])

  function updateQuery(next: { filter?: Filter; page?: number }) {
    const params = new URLSearchParams(searchParams)
    if (next.filter !== undefined) {
      if (next.filter === 'all') params.delete('progress')
      else params.set('progress', next.filter)
      params.delete('page')
    }
    if (next.page !== undefined) {
      if (next.page > 1) params.set('page', String(next.page))
      else params.delete('page')
    }
    setSearchParams(params)
  }

  const filtered = state.kind === 'ready' ? state.rows.filter((r) => filter === 'all' || progressOf(r) === filter) : []
  const totalCount = filtered.length
  const totalPages = Math.max(1, Math.ceil(totalCount / PAGE_SIZE))
  const rows = filtered.slice((page - 1) * PAGE_SIZE, page * PAGE_SIZE)

  return (
    <section>
      <div className="page-header">
        <div>
          <h2>Purchase Requests</h2>
          <p className="muted">Requests whose need has been approved. Pick one to start entering supplier quotations.</p>
        </div>
      </div>

      <FlashNotice notice={notice} />

      <div className="toolbar">
        <label className="inline-field">
          <span>Quotation progress</span>
          <select value={filter} onChange={(e) => updateQuery({ filter: e.target.value as Filter })}>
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

      {state.kind === 'ready' && rows.length === 0 && (
        <div className="empty-state">
          <p>{EMPTY_TEXT[filter]}</p>
        </div>
      )}

      {state.kind === 'ready' && rows.length > 0 && (
        <>
          <div className="table-wrap">
            <table className="data-table">
              <thead>
                <tr>
                  <th scope="col">Request</th>
                  <th scope="col">Requested by</th>
                  <th scope="col">Quotations</th>
                </tr>
              </thead>
              <tbody>
                {rows.map((row) => {
                  const { item } = row
                  const to = `/procurement/quotations/${item.id}`
                  return (
                    <tr
                      key={item.id}
                      className="clickable-row"
                      onClick={(e) => {
                        if ((e.target as HTMLElement).closest('a')) return
                        navigate(to)
                      }}
                    >
                      <td className="reason-cell">
                        <Link to={to} className="clamp-2" title={item.reason}>
                          {item.reason}
                        </Link>
                      </td>
                      <td>{item.requesterId}</td>
                      <td>
                        <QuotationCountBadge row={row} />
                      </td>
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

const BADGE_CLASS: Record<Progress, string> = {
  'not-started': 'status-submitted',
  'in-progress': 'status-returned',
  ready: 'stage-ready',
  returned: 'status-returned',
  rejected: 'status-rejected',
  sent: 'stage-waiting',
  approved: 'stage-ready',
  ordered: 'stage-ready',
}

const FIXED_LABEL: Partial<Record<Progress, string>> = {
  returned: 'Returned by finance',
  rejected: 'Rejected by finance',
  sent: 'Sent to finance',
  approved: 'Quotation approved',
  ordered: 'Order created',
}

/** Số báo giá đã nhập, ví dụ "1 quotation"; màu theo tiến độ. */
function QuotationCountBadge({ row }: { row: Row }) {
  const progress = progressOf(row)
  if (!progress) return <span className="status-badge">{row.item.status}</span>
  const fixed = FIXED_LABEL[progress]
  if (fixed) return <span className={`status-badge ${BADGE_CLASS[progress]}`}>{fixed}</span>
  const count = row.progress.quotationCount
  return (
    <span className={`status-badge ${BADGE_CLASS[progress]}`}>
      {count === 0 ? 'No quotations' : `${count} quotation${count === 1 ? '' : 's'}`}
    </span>
  )
}
