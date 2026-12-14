import { ArrowLeft, CheckCircle2, ReceiptText } from 'lucide-react'
import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { ApiError } from '../../../api/client'
import { getPurchaseOrder, type PurchaseOrder } from '../../../api/orders'
import { getRequest } from '../../../api/requests'
import { FlashNotice, useFlashNotice } from '../../../components/RequestInfo'
import { formatDateTime } from '../../../utils/format'
import { OrderSummary } from './OrderSummary'
import { ORDER_STATUS_TEXT, orderNumber } from './orderFormat'

type LoadState =
  | { kind: 'loading' }
  | { kind: 'error'; status: number; message: string }
  | { kind: 'ready'; order: PurchaseOrder; reason: string }

/** Chi tiết đơn hàng đã lưu (theo mã đề xuất, vì API đơn hàng gắn với đề xuất). */
export function OrderDetailPage() {
  const { id = '' } = useParams()
  const notice = useFlashNotice()
  const [state, setState] = useState<LoadState>({ kind: 'loading' })
  const [reloadKey, setReloadKey] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    Promise.all([getPurchaseOrder(id, controller.signal), getRequest(id, controller.signal)])
      .then(([order, request]) => setState({ kind: 'ready', order, reason: request.reason }))
      .catch((err: unknown) => {
        if (controller.signal.aborted) return
        setState({
          kind: 'error',
          status: err instanceof ApiError ? err.status : 0,
          message: err instanceof ApiError ? err.message : 'Could not load the purchase order.',
        })
      })
    return () => controller.abort()
  }, [id, reloadKey])

  const backLink = (
    <Link to="/procurement/orders" className="back-link">
      <ArrowLeft size={16} aria-hidden="true" />
      Back to Purchase Orders
    </Link>
  )

  if (state.kind === 'loading') {
    return (
      <section>
        {backLink}
        <p className="muted">Loading purchase order…</p>
      </section>
    )
  }

  if (state.kind === 'error') {
    return (
      <section>
        {backLink}
        <h2>{state.status === 404 ? 'Purchase order not found' : 'Could not load this purchase order'}</h2>
        {state.status !== 404 && (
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

  const { order, reason } = state
  return (
    <section className="detail-page entry-page">
      {backLink}
      <div className="page-header">
        <div>
          <h2>Purchase Order {orderNumber(order.id)}</h2>
          <p className="muted">{reason}</p>
        </div>
        <span className="status-badge stage-ready">{ORDER_STATUS_TEXT[order.status] ?? order.status}</span>
      </div>

      <FlashNotice notice={notice} />

      <div className="callout callout-success">
        <CheckCircle2 size={20} aria-hidden="true" />
        <div className="callout-body">
          <strong>Created by {order.createdBy}</strong>
          <p className="muted">{formatDateTime(order.createdAtUtc)}</p>
          <p>Finance records the goods when they arrive.</p>
        </div>
      </div>

      <OrderSummary
        supplierName={order.supplierName}
        supplierFacts={[
          ['Request', reason],
          ['Currency', order.currency],
        ]}
        lines={order.lines.map((l) => ({ key: l.id, name: l.productName, quantity: l.quantity, unitPrice: l.unitPrice }))}
        totals={order}
      />

      <div className="form-actions">
        <Link to={`/procurement/quotations/${order.requestId}`} className="button-link secondary icon-text">
          <ReceiptText size={16} aria-hidden="true" />
          View the request’s quotations
        </Link>
      </div>
    </section>
  )
}
