import { ArrowLeft } from 'lucide-react'
import { useEffect, useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { ApiError } from '../../../api/client'
import { listQuotations, type QuotationSummary } from '../../../api/quotations'
import type { RequestSummary } from '../../../api/requests'
import { formatMoney } from '../../../utils/format'
import { listAllRequests } from './loadAll'
import { OrderForm } from './OrderForm'
import { newOrderPath } from './orderFormat'

/**
 * New Purchase Order: chưa chọn đề xuất thì cho chọn trong các đề xuất Finance đã duyệt giá và chưa có đơn
 * (QuoteApproved — tạo đơn xong đề xuất chuyển sang Ordered nên tự rời danh sách); đã chọn (`?request=`)
 * thì hiện form Create Purchase Order dùng chung. Trang báo giá cũng mở thẳng vào đây kèm `?request=`.
 */
export function NewOrderPage() {
  const [searchParams] = useSearchParams()
  const requestId = searchParams.get('request')
  // Mở từ trang báo giá: Back và Cancel về đề xuất đó. Mở từ New Purchase Order: Back về danh sách chọn đề xuất
  // (để chọn đề xuất khác), Cancel về danh sách Purchase Orders. Đang ở danh sách chọn: Back về Purchase Orders.
  const fromRequest = requestId !== null && searchParams.get('from') === 'request'
  const back = fromRequest
    ? { to: `/procurement/quotations/${requestId}`, label: 'Back' }
    : requestId
      ? { to: '/procurement/orders/new', label: 'Back' }
      : { to: '/procurement/orders', label: 'Back' }
  const cancelTo = fromRequest ? back.to : '/procurement/orders'

  return (
    <section className="detail-page entry-page">
      <Link to={back.to} className="back-link">
        <ArrowLeft size={16} aria-hidden="true" />
        {back.label}
      </Link>
      <div className="page-header">
        <div>
          <h2>Create Purchase Order</h2>
          <p className="muted">
            {requestId
              ? 'Details are filled in from the quotation approved by finance.'
              : 'Choose a request whose quotation has been approved by finance.'}
          </p>
        </div>
      </div>
      {requestId ? <OrderForm key={requestId} requestId={requestId} cancelTo={cancelTo} /> : <RequestPicker />}
    </section>
  )
}

interface Option {
  item: RequestSummary
  approved: QuotationSummary | null
}

type LoadState = { kind: 'loading' } | { kind: 'error'; message: string } | { kind: 'ready'; options: Option[] }

/** Danh sách đề xuất đã duyệt giá, chưa có đơn hàng, kèm nhà cung cấp và tổng tiền của báo giá đã duyệt. */
function RequestPicker() {
  const navigate = useNavigate()
  const select = (id: string) => navigate(newOrderPath(id, 'orders'))
  const [state, setState] = useState<LoadState>({ kind: 'loading' })
  const [reloadKey, setReloadKey] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    const { signal } = controller
    setState({ kind: 'loading' })
    listAllRequests('QuoteApproved', signal)
      .then((items) =>
        Promise.all(
          items.map(async (item) => ({
            item,
            approved: (await listQuotations(item.id, signal)).find((q) => q.isSelected) ?? null,
          })),
        ),
      )
      .then((options) => setState({ kind: 'ready', options }))
      .catch((err: unknown) => {
        if (signal.aborted) return
        setState({ kind: 'error', message: err instanceof ApiError ? err.message : 'Could not load requests.' })
      })
    return () => controller.abort()
  }, [reloadKey])

  if (state.kind === 'loading') return <p className="muted">Loading requests…</p>
  if (state.kind === 'error') {
    return (
      <div className="notice error" role="alert">
        <span>{state.message}</span>
        <button type="button" className="secondary" onClick={() => setReloadKey((k) => k + 1)}>
          Try again
        </button>
      </div>
    )
  }
  if (state.options.length === 0) {
    return (
      <div className="empty-state">
        <p>No requests are ready for a purchase order. A request appears here after finance approves its quotation.</p>
      </div>
    )
  }

  return (
    <div className="table-wrap">
      <table className="data-table">
        <thead>
          <tr>
            <th scope="col">Request</th>
            <th scope="col">Requested by</th>
            <th scope="col">Approved supplier</th>
            <th scope="col" className="num">Total</th>
            <th scope="col">
              <span className="visually-hidden">Select</span>
            </th>
          </tr>
        </thead>
        <tbody>
          {state.options.map(({ item, approved }) => (
            <tr key={item.id} className="clickable-row" onClick={() => select(item.id)}>
              <td className="reason-cell">
                <span className="clamp-2" title={item.reason}>
                  {item.reason}
                </span>
              </td>
              <td>{item.requesterId}</td>
              <td>{approved?.supplierName ?? '—'}</td>
              <td className="num">{approved ? formatMoney(approved.grandTotal) : '—'}</td>
              <td className="num">
                <button
                  type="button"
                  className="secondary"
                  onClick={(e) => {
                    e.stopPropagation()
                    select(item.id)
                  }}
                >
                  Select
                </button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
