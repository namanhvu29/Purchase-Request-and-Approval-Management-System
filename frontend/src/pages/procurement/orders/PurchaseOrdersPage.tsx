import { Plus, RefreshCw } from 'lucide-react'
import { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { ApiError } from '../../../api/client'
import { getPurchaseOrder, ORDERED_STATUSES, type PurchaseOrder } from '../../../api/orders'
import { formatDateTime, formatMoney } from '../../../utils/format'
import { listAllRequests } from './loadAll'
import { ORDER_STATUS_TEXT, orderNumber } from './orderFormat'

interface Row {
  order: PurchaseOrder
  reason: string
}

type LoadState = { kind: 'loading' } | { kind: 'error'; message: string } | { kind: 'ready'; rows: Row[] }

/**
 * Danh sách đơn hàng của Procurement Officer, đọc từ API nên đơn tạo ở trang báo giá hay ở đây đều có mặt
 * và vẫn còn sau khi tải lại. API chưa có danh sách đơn hàng, nên lấy các đề xuất đã đặt hàng rồi đọc đơn của từng đề xuất.
 */
export function PurchaseOrdersPage() {
  const navigate = useNavigate()
  const [state, setState] = useState<LoadState>({ kind: 'loading' })
  const [reloadKey, setReloadKey] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    const { signal } = controller
    setState({ kind: 'loading' })
    Promise.all(ORDERED_STATUSES.map((status) => listAllRequests(status, signal)))
      .then((groups) =>
        Promise.all(
          groups.flat().map(async (item) => ({ order: await getPurchaseOrder(item.id, signal), reason: item.reason })),
        ),
      )
      .then((rows) => {
        rows.sort((a, b) => b.order.createdAtUtc.localeCompare(a.order.createdAtUtc))
        setState({ kind: 'ready', rows })
      })
      .catch((err: unknown) => {
        if (signal.aborted) return
        setState({ kind: 'error', message: err instanceof ApiError ? err.message : 'Could not load purchase orders.' })
      })
    return () => controller.abort()
  }, [reloadKey])

  return (
    <section>
      <div className="page-header">
        <div>
          <h2>Purchase Orders</h2>
          <p className="muted">Orders created from quotations approved by finance.</p>
        </div>
        <Link to="/procurement/orders/new" className="button-link icon-text">
          <Plus size={16} aria-hidden="true" />
          New Purchase Order
        </Link>
      </div>

      <div className="toolbar">
        <span />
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
          <p>No purchase orders yet.</p>
          <Link to="/procurement/orders/new">Create the first purchase order</Link>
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
                <th scope="col" className="num">Total</th>
                <th scope="col">Created</th>
                <th scope="col">Status</th>
              </tr>
            </thead>
            <tbody>
              {state.rows.map(({ order, reason }) => {
                const to = `/procurement/orders/${order.requestId}`
                return (
                  <tr
                    key={order.id}
                    className="clickable-row"
                    onClick={(e) => {
                      if ((e.target as HTMLElement).closest('a')) return
                      navigate(to)
                    }}
                  >
                    <td>
                      <Link to={to}>{orderNumber(order.id)}</Link>
                    </td>
                    <td className="reason-cell">
                      <span className="clamp-2" title={reason}>
                        {reason}
                      </span>
                    </td>
                    <td>{order.supplierName}</td>
                    <td className="num">{formatMoney(order.grandTotal)}</td>
                    <td>
                      {formatDateTime(order.createdAtUtc)}
                      <div className="muted">by {order.createdBy}</div>
                    </td>
                    <td>
                      <span className="status-badge stage-ready">{ORDER_STATUS_TEXT[order.status] ?? order.status}</span>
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
