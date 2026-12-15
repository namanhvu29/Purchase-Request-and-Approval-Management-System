import { RefreshCw } from 'lucide-react'
import { useEffect, useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { ApiError } from '../../api/client'
import { getPurchaseOrder, type PurchaseOrder } from '../../api/orders'
import type { RequestStatus } from '../../api/requests'
import { FlashNotice, useFlashNotice } from '../../components/RequestInfo'
import { formatDateTime } from '../../utils/format'
import { listAllRequests } from '../procurement/orders/loadAll'
import { ORDER_STATUS_TEXT, orderNumber } from '../procurement/orders/orderFormat'
import { receivedTotals, RECEIVING_STATUS_CLASS } from './receivingFormat'

/**
 * Bộ lọc trên URL (`?status=`); không có tham số nghĩa là đơn còn thiếu hàng (Ordered, PartiallyReceived).
 * Chưa có lọc Closed vì màn này chưa có bước đóng đơn; đơn Closed (nếu có) vẫn nằm trong All orders.
 */
const FILTERS = [
  { value: 'awaiting', label: 'Awaiting delivery', statuses: ['Ordered', 'PartiallyReceived'] },
  { value: 'partial', label: 'Partially received', statuses: ['PartiallyReceived'] },
  { value: 'received', label: 'Fully received', statuses: ['Received'] },
  { value: 'all', label: 'All orders', statuses: ['Ordered', 'PartiallyReceived', 'Received', 'Closed'] },
] as const satisfies readonly { value: string; label: string; statuses: readonly RequestStatus[] }[]
type Filter = (typeof FILTERS)[number]['value']

const EMPTY_TEXT: Record<Filter, string> = {
  awaiting: 'No purchase orders are waiting for delivery.',
  partial: 'No purchase orders are partially received.',
  received: 'No purchase orders have been fully received yet.',
  all: 'No purchase orders yet.',
}

interface Row {
  order: PurchaseOrder
  reason: string
}

type LoadState = { kind: 'loading' } | { kind: 'error'; message: string } | { kind: 'ready'; rows: Row[] }

/**
 * Danh sách đơn hàng để Finance Officer nhận hàng: số lượng đã nhận trên tổng số đặt và đợt giao gần nhất.
 * API chưa có danh sách đơn hàng, nên lấy các đề xuất theo trạng thái rồi đọc đơn của từng đề xuất.
 */
export function ReceivingQueuePage() {
  const navigate = useNavigate()
  const [searchParams, setSearchParams] = useSearchParams()
  const filter = FILTERS.find((f) => f.value === searchParams.get('status')) ?? FILTERS[0]
  const [state, setState] = useState<LoadState>({ kind: 'loading' })
  const [reloadKey, setReloadKey] = useState(0)
  const notice = useFlashNotice()

  useEffect(() => {
    const controller = new AbortController()
    const { signal } = controller
    setState({ kind: 'loading' })
    Promise.all(filter.statuses.map((status) => listAllRequests(status, signal)))
      .then((groups) =>
        Promise.all(
          groups.flat().map(async (item) => ({ order: await getPurchaseOrder(item.id, signal), reason: item.reason })),
        ),
      )
      .then((rows) => {
        // Đơn cũ nhất trước: đơn chờ lâu nhất được nhận trước.
        rows.sort((a, b) => a.order.createdAtUtc.localeCompare(b.order.createdAtUtc))
        setState({ kind: 'ready', rows })
      })
      .catch((err: unknown) => {
        if (signal.aborted) return
        setState({ kind: 'error', message: err instanceof ApiError ? err.message : 'Could not load purchase orders.' })
      })
    return () => controller.abort()
  }, [filter, reloadKey])

  function changeFilter(value: Filter) {
    const params = new URLSearchParams(searchParams)
    if (value === 'awaiting') params.delete('status')
    else params.set('status', value)
    setSearchParams(params)
  }

  return (
    <section>
      <div className="page-header">
        <div>
          <h2>Receiving &amp; Reconciliation</h2>
          <p className="muted">
            Purchase orders from procurement. Open an order to record what the supplier delivered and check what is
            still missing.
          </p>
        </div>
      </div>

      <FlashNotice notice={notice} />

      <div className="toolbar">
        <label className="inline-field">
          <span>Status</span>
          <select value={filter.value} onChange={(e) => changeFilter(e.target.value as Filter)}>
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

      {state.kind === 'loading' && <p className="muted">Loading purchase orders…</p>}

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
        <div className="table-wrap">
          <table className="data-table">
            <thead>
              <tr>
                <th scope="col">Order</th>
                <th scope="col">Request</th>
                <th scope="col">Supplier</th>
                <th scope="col" className="num">Received</th>
                <th scope="col">Last delivery</th>
                <th scope="col">Status</th>
              </tr>
            </thead>
            <tbody>
              {state.rows.map(({ order, reason }) => {
                const to = `/finance/receipts/${order.requestId}`
                // Màn nhận hàng dùng bộ lọc này cho nút Back.
                const linkState = { queueSearch: searchParams.toString() }
                const totals = receivedTotals(order)
                const last = order.receipts.at(-1)
                return (
                  <tr
                    key={order.id}
                    className="clickable-row"
                    onClick={(e) => {
                      if ((e.target as HTMLElement).closest('a')) return
                      navigate(to, { state: linkState })
                    }}
                  >
                    <td>
                      <Link to={to} state={linkState}>
                        {orderNumber(order.id)}
                      </Link>
                    </td>
                    <td className="reason-cell">
                      <span className="clamp-2" title={reason}>
                        {reason}
                      </span>
                    </td>
                    <td>{order.supplierName}</td>
                    <td className="num">
                      {totals.received} of {totals.ordered}
                      {totals.remaining > 0 && <div className="muted">{totals.remaining} missing</div>}
                    </td>
                    <td>
                      {last ? (
                        <>
                          {formatDateTime(last.receivedAtUtc)}
                          <div className="muted">
                            {order.receipts.length} deliver{order.receipts.length === 1 ? 'y' : 'ies'}
                          </div>
                        </>
                      ) : (
                        <span className="muted">None yet</span>
                      )}
                    </td>
                    <td>
                      <span className={`status-badge ${RECEIVING_STATUS_CLASS[order.status] ?? ''}`}>
                        {ORDER_STATUS_TEXT[order.status] ?? order.status}
                      </span>
                    </td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>
      )}
    </section>
  )
}
