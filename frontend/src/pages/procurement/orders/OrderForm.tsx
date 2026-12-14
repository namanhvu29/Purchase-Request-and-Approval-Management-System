import { ArrowRight, Info, ShoppingCart } from 'lucide-react'
import { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { ApiError } from '../../../api/client'
import { createPurchaseOrder, getQuotedLines, hasPurchaseOrder, type QuotedLine } from '../../../api/orders'
import { ConfirmDialog } from '../../../components/ConfirmDialog'
import { RequestLoadError } from '../../../components/RequestInfo'
import { formatDate, formatDateTime, formatMoney } from '../../../utils/format'
import { useQuotationData } from '../useQuotationData'
import { OrderSummary } from './OrderSummary'

/**
 * Form Create Purchase Order dùng chung cho trang báo giá và menu Purchase Orders. Tự điền nhà cung cấp,
 * mặt hàng, số lượng, đơn giá và tổng tiền từ báo giá Finance đã duyệt; tạo xong thì mở chi tiết đơn.
 */
interface Props {
  requestId: string
  /** Nơi Cancel quay về (trang báo giá của đề xuất hoặc danh sách Purchase Orders). */
  cancelTo: string
}

export function OrderForm({ requestId, cancelTo }: Props) {
  const navigate = useNavigate()
  const [state, reload] = useQuotationData(requestId, 'entered')
  const [prices, setPrices] = useState<QuotedLine[] | null>(null)
  const [confirming, setConfirming] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const approved = state.kind === 'ready' ? (state.quotations.find((q) => q.isSelected) ?? null) : null

  // Đơn giá từng dòng chỉ có trong bản XML của báo giá; nếu không đọc được thì vẫn tạo đơn được (backend tự lấy giá).
  useEffect(() => {
    if (!approved) return
    const controller = new AbortController()
    getQuotedLines(requestId, approved.id, controller.signal)
      .then(setPrices)
      .catch(() => {
        if (!controller.signal.aborted) setPrices([])
      })
    return () => controller.abort()
  }, [requestId, approved?.id]) // eslint-disable-line react-hooks/exhaustive-deps

  if (state.kind === 'loading') return <p className="muted">Loading request…</p>
  if (state.kind === 'error') return <RequestLoadError state={state} onRetry={reload} />

  const { request, history } = state

  if (hasPurchaseOrder(request.status)) {
    return (
      <div className="callout callout-info">
        <Info size={20} aria-hidden="true" />
        <div className="callout-body">
          <strong>This request already has a purchase order</strong>
          <Link to={`/procurement/orders/${request.id}`} className="compare-link icon-text">
            View purchase order
            <ArrowRight size={16} aria-hidden="true" />
          </Link>
        </div>
      </div>
    )
  }

  if (request.status !== 'QuoteApproved' || !approved) {
    return (
      <div className="callout callout-info">
        <Info size={20} aria-hidden="true" />
        <div className="callout-body">
          <strong>Waiting for finance approval</strong>
          <p>You can create the purchase order after finance approves one of this request’s quotations.</p>
        </div>
      </div>
    )
  }

  const quote = approved
  const approval = [...history].reverse().find((e) => e.action === 'QuoteApproved')
  const priceOf = (name: string) => prices?.find((p) => p.productName === name)?.unitPrice ?? null

  async function create() {
    if (busy) return
    setConfirming(false)
    setBusy(true)
    setError(null)
    try {
      await createPurchaseOrder(request.id, request.version)
      navigate(`/procurement/orders/${request.id}`, { state: { notice: 'Purchase order created.' } })
    } catch (err) {
      setError(
        err instanceof ApiError && err.status === 409
          ? 'The purchase order was not created. The request has changed or already has an order. Reload to see the latest data.'
          : err instanceof ApiError
            ? err.message
            : 'Could not create the purchase order.',
      )
      setBusy(false)
    }
  }

  return (
    <>
      {error && (
        <div className="notice error" role="alert">
          <span>{error}</span>
          <button type="button" className="secondary" onClick={reload}>
            Reload
          </button>
        </div>
      )}

      <OrderSummary
        supplierName={quote.supplierName}
        supplierFacts={[
          ['Request', request.reason],
          ['Delivery lead time', `${quote.leadTimeDays} day${quote.leadTimeDays === 1 ? '' : 's'}`],
          ['Quotation valid until', formatDate(quote.validUntil)],
          ...(approval
            ? ([['Approved by finance', `${approval.actorId}, ${formatDateTime(approval.atUtc)}`]] as [string, string][])
            : []),
        ]}
        lines={request.lines.map((l) => ({
          key: l.id,
          name: l.productName,
          quantity: l.quantity,
          unitPrice: priceOf(l.productName),
        }))}
        totals={quote}
      />

      <div className="form-actions">
        <button type="button" className="secondary" disabled={busy} onClick={() => navigate(cancelTo)}>
          Cancel
        </button>
        <button type="button" className="icon-text" disabled={busy} onClick={() => setConfirming(true)}>
          <ShoppingCart size={16} aria-hidden="true" />
          {busy ? 'Creating…' : 'Create Purchase Order'}
        </button>
      </div>

      <ConfirmDialog
        open={confirming}
        title="Create this purchase order?"
        confirmLabel="Create Purchase Order"
        onConfirm={() => void create()}
        onCancel={() => setConfirming(false)}
      >
        <p>
          Create a purchase order to <strong>{quote.supplierName}</strong> for{' '}
          <strong>{formatMoney(quote.grandTotal)}</strong>?
        </p>
        <p className="muted">
          The purchase order uses the approved quotation as it is. Items, quantities and prices cannot be changed after
          it is created.
        </p>
        <p className="muted">Each request can have only one purchase order.</p>
      </ConfirmDialog>
    </>
  )
}
