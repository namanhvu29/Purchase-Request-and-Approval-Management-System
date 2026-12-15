import { ArrowLeft, PackageCheck, Signature } from 'lucide-react'
import { useCallback, useEffect, useState } from 'react'
import { Link, useLocation, useParams } from 'react-router-dom'
import { ApiError } from '../../api/client'
import {
  canReceive,
  confirmHandover,
  getPurchaseOrder,
  HANDOVER_NOTE_MAX_LENGTH,
  recordReceipt,
  type PurchaseOrder,
} from '../../api/orders'
import { getRequest } from '../../api/requests'
import { ConfirmDialog } from '../../components/ConfirmDialog'
import { formatDateTime } from '../../utils/format'
import { ORDER_STATUS_TEXT, orderNumber } from '../procurement/orders/orderFormat'
import { receivedTotals, RECEIVING_STATUS_CLASS } from './receivingFormat'

const QUEUE_PATH = '/finance/receipts'

type LoadState =
  | { kind: 'loading' }
  | { kind: 'error'; message: string; notFound: boolean }
  | { kind: 'ready'; order: PurchaseOrder; reason: string }

type Result = { kind: 'success' | 'error'; message: string }

/** Số lượng nhập cho đợt giao này: trống là 0; phải là số nguyên từ 0 đến số còn thiếu. */
function parseQuantity(value: string, remaining: number): { quantity: number; error: string | null } {
  const text = value.trim()
  if (text === '') return { quantity: 0, error: null }
  if (!/^\d+$/.test(text)) return { quantity: 0, error: 'Enter a whole number.' }
  const quantity = Number(text)
  if (quantity > remaining) return { quantity, error: `Only ${remaining} still missing.` }
  return { quantity, error: null }
}

/**
 * Màn nhận hàng của Finance Officer cho một đơn hàng: số lượng đã đặt, đã nhận và còn thiếu của từng mặt hàng,
 * ô nhập số lượng giao đợt này (POST .../order/receipts), lịch sử các đợt giao, và xác nhận bàn giao
 * (POST .../order/handover) khi đã nhận đủ mọi mặt hàng. Đợt giao và bàn giao đã ghi không sửa được.
 */
export function ReceivingPage() {
  const { id = '' } = useParams()
  const location = useLocation()
  const queueSearch = (location.state as { queueSearch?: string } | null)?.queueSearch
  const queuePath = queueSearch ? `${QUEUE_PATH}?${queueSearch}` : QUEUE_PATH

  const [state, setState] = useState<LoadState>({ kind: 'loading' })
  const [reloadKey, setReloadKey] = useState(0)
  const [inputs, setInputs] = useState<Record<string, string>>({})
  const [confirming, setConfirming] = useState(false)
  const [busy, setBusy] = useState(false)
  const [result, setResult] = useState<Result | null>(null)
  const [handoverOpen, setHandoverOpen] = useState(false)
  const [handoverNote, setHandoverNote] = useState('')

  const reload = useCallback(() => setReloadKey((k) => k + 1), [])

  useEffect(() => {
    const controller = new AbortController()
    const { signal } = controller
    setState((prev) => (prev.kind === 'ready' ? prev : { kind: 'loading' }))
    Promise.all([getPurchaseOrder(id, signal), getRequest(id, signal)])
      .then(([order, request]) => setState({ kind: 'ready', order, reason: request.reason }))
      .catch((err: unknown) => {
        if (signal.aborted) return
        setState({
          kind: 'error',
          notFound: err instanceof ApiError && err.status === 404,
          message: err instanceof ApiError ? err.message : 'Could not load the purchase order.',
        })
      })
    return () => controller.abort()
  }, [id, reloadKey])

  const backLink = (
    <Link to={queuePath} className="back-link">
      <ArrowLeft size={16} aria-hidden="true" />
      Back to Receiving &amp; Reconciliation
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
        <div className="notice error" role="alert">
          <span>{state.notFound ? 'This request has no purchase order.' : state.message}</span>
          {!state.notFound && (
            <button type="button" className="secondary" onClick={reload}>
              Try again
            </button>
          )}
        </div>
      </section>
    )
  }

  const { order, reason } = state
  const receiving = canReceive(order.status)
  const totals = receivedTotals(order)
  const names = new Map(order.lines.map((l) => [l.id, l.productName]))

  const entries = order.lines.map((line) => ({ line, ...parseQuantity(inputs[line.id] ?? '', line.remainingQuantity) }))
  const hasError = entries.some((e) => e.error)
  const batch = entries.filter((e) => !e.error && e.quantity > 0)
  const batchTotal = batch.reduce((sum, e) => sum + e.quantity, 0)
  const completes = batch.length > 0 && entries.every((e) => e.quantity === e.line.remainingQuantity)

  // Bàn giao: chỉ khi đã nhận đủ (Received) và chưa xác nhận; backend kiểm tra lại cùng điều kiện.
  const handover = order.handover
  const canHandover = order.status === 'Received' && handover === null

  async function submitHandover() {
    if (busy || !canHandover || handoverNote.length > HANDOVER_NOTE_MAX_LENGTH) return
    setHandoverOpen(false)
    setBusy(true)
    setResult(null)
    try {
      const updated = await confirmHandover(order.requestId, handoverNote.trim(), order.version)
      setState({ kind: 'ready', order: updated, reason })
      setHandoverNote('')
      setResult({ kind: 'success', message: 'Handover confirmed.' })
    } catch (err) {
      setResult({
        kind: 'error',
        message:
          err instanceof ApiError && err.status === 409
            ? 'The handover was not saved because the order changed since you opened it, for example someone else already confirmed it. The latest data has been loaded.'
            : err instanceof ApiError
              ? err.message
              : 'Could not confirm the handover. Nothing was saved; try again.',
      })
      if (err instanceof ApiError && err.status === 409) reload()
    } finally {
      setBusy(false)
    }
  }

  function fillRemaining() {
    setResult(null)
    setInputs(Object.fromEntries(order.lines.map((l) => [l.id, l.remainingQuantity > 0 ? String(l.remainingQuantity) : ''])))
  }

  async function submit() {
    if (busy || batch.length === 0 || hasError) return
    setConfirming(false)
    setBusy(true)
    setResult(null)
    try {
      const updated = await recordReceipt(
        order.requestId,
        batch.map((e) => ({ purchaseOrderLineId: e.line.id, quantity: e.quantity })),
        order.version,
      )
      setState({ kind: 'ready', order: updated, reason })
      setInputs({})
      setResult({
        kind: 'success',
        message:
          updated.status === 'Received'
            ? `Delivery recorded (${batchTotal} item${batchTotal === 1 ? '' : 's'}). All items on this order have been received.`
            : `Delivery recorded (${batchTotal} item${batchTotal === 1 ? '' : 's'}).`,
      })
    } catch (err) {
      setResult({
        kind: 'error',
        message:
          err instanceof ApiError && err.status === 409
            ? 'The delivery was not recorded because the order changed since you opened it. The latest quantities have been loaded; check them and try again.'
            : err instanceof ApiError
              ? err.message
              : 'Could not record the delivery. Nothing was saved; try again.',
      })
      if (err instanceof ApiError && err.status === 409) reload()
    } finally {
      setBusy(false)
    }
  }

  return (
    <section>
      {backLink}

      <div className="page-header">
        <div>
          <h2>
            Receive {orderNumber(order.id)}{' '}
            <span className={`status-badge ${RECEIVING_STATUS_CLASS[order.status] ?? ''}`}>
              {ORDER_STATUS_TEXT[order.status] ?? order.status}
            </span>
          </h2>
          <p className="muted">
            {order.supplierName} · ordered {formatDateTime(order.createdAtUtc)} by {order.createdBy}
          </p>
          <p className="reason-text">{reason}</p>
        </div>
      </div>

      {result && (
        <div className={`notice ${result.kind}`} role={result.kind === 'success' ? 'status' : 'alert'}>
          <span>{result.message}</span>
        </div>
      )}

      {!receiving && result?.kind !== 'success' && (
        <div className="notice success" role="status">
          <span>
            {order.status === 'Closed'
              ? 'This order is closed. No more deliveries can be recorded.'
              : 'All items on this order have been received.'}
          </span>
        </div>
      )}

      <div className="panel-card receiving-card">
        <div className="panel-head">
          <h3>Items</h3>
          <span className="muted">
            {totals.received} of {totals.ordered} received
            {totals.remaining > 0 && ` · ${totals.remaining} missing`}
          </span>
        </div>
        <form
          onSubmit={(e) => {
            e.preventDefault()
            if (batch.length > 0 && !hasError) setConfirming(true)
          }}
        >
          <div className="table-wrap flush-table">
            <table className="data-table">
              <thead>
                <tr>
                  <th scope="col">Item</th>
                  <th scope="col" className="num">Ordered</th>
                  <th scope="col" className="num">Received</th>
                  <th scope="col" className="num">Missing</th>
                  {receiving && (
                    <th scope="col" className="num">
                      This delivery
                    </th>
                  )}
                </tr>
              </thead>
              <tbody>
                {entries.map(({ line, error }) => {
                  const inputId = `receive-${line.id}`
                  return (
                    <tr key={line.id}>
                      <td>{line.productName}</td>
                      <td className="num">{line.quantity}</td>
                      <td className="num">{line.receivedQuantity}</td>
                      <td className="num">
                        {line.remainingQuantity > 0 ? (
                          <strong className="missing-qty">{line.remainingQuantity}</strong>
                        ) : (
                          <span className="muted">0</span>
                        )}
                      </td>
                      {receiving && (
                        <td className="num receive-cell">
                          {line.remainingQuantity > 0 ? (
                            <>
                              <input
                                id={inputId}
                                type="number"
                                inputMode="numeric"
                                min={0}
                                max={line.remainingQuantity}
                                step={1}
                                placeholder="0"
                                value={inputs[line.id] ?? ''}
                                aria-label={`Quantity of ${line.productName} in this delivery`}
                                aria-invalid={error ? 'true' : undefined}
                                aria-describedby={error ? `${inputId}-error` : undefined}
                                disabled={busy}
                                onChange={(e) => {
                                  setResult(null)
                                  setInputs((prev) => ({ ...prev, [line.id]: e.target.value }))
                                }}
                              />
                              {error && (
                                <div id={`${inputId}-error`} className="error receive-error">
                                  {error}
                                </div>
                              )}
                            </>
                          ) : (
                            <span className="muted">Complete</span>
                          )}
                        </td>
                      )}
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>

          {receiving && (
            <div className="receive-actions">
              <span className="muted">
                {hasError
                  ? 'Fix the highlighted quantities before recording the delivery.'
                  : batch.length === 0
                    ? 'Enter the quantity delivered for each item that arrived.'
                  : `${batchTotal} item${batchTotal === 1 ? '' : 's'} in this delivery${completes ? ' — this completes the order.' : '.'}`}
              </span>
              <div className="receive-buttons">
                <button type="button" className="secondary" onClick={fillRemaining} disabled={busy}>
                  Fill missing quantities
                </button>
                <button type="submit" className="icon-text" disabled={busy || batch.length === 0 || hasError}>
                  <PackageCheck size={16} aria-hidden="true" />
                  {busy ? 'Recording…' : 'Record delivery'}
                </button>
              </div>
            </div>
          )}
        </form>
      </div>

      <div className="panel-card receiving-card">
        <div className="panel-head">
          <h3>Handover</h3>
          {handover && <span className="status-badge stage-ready">Confirmed</span>}
        </div>
        <div className="panel-body">
          {handover ? (
            <dl className="handover-facts">
              <div>
                <dt>Confirmed by</dt>
                <dd>{handover.signedBy}</dd>
              </div>
              <div>
                <dt>Handed over</dt>
                <dd>{formatDateTime(handover.signedAtUtc)}</dd>
              </div>
              {handover.note && (
                <div className="handover-note">
                  <dt>Note</dt>
                  <dd>{handover.note}</dd>
                </div>
              )}
            </dl>
          ) : (
            <div className="handover-pending">
              <p className="muted">
                {canHandover
                  ? 'All items have been received. Confirm the handover once the goods have been handed over.'
                  : order.status === 'Closed'
                    ? 'This order was closed without a recorded handover.'
                    : `Handover can be confirmed once all items have been received (${totals.remaining} still missing).`}
              </p>
              <button
                type="button"
                className="icon-text"
                disabled={!canHandover || busy}
                onClick={() => {
                  setResult(null)
                  setHandoverNote('')
                  setHandoverOpen(true)
                }}
              >
                <Signature size={16} aria-hidden="true" />
                Confirm Handover
              </button>
            </div>
          )}
        </div>
      </div>

      <div className="panel-card receiving-card">
        <div className="panel-head">
          <h3>Delivery history</h3>
          <span className="muted">
            {order.receipts.length} deliver{order.receipts.length === 1 ? 'y' : 'ies'}
          </span>
        </div>
        {order.receipts.length === 0 ? (
          <div className="panel-body">
            <p className="muted">No deliveries recorded yet.</p>
          </div>
        ) : (
          <ol className="delivery-list">
            {order.receipts
              .map((receipt, index) => ({ receipt, number: index + 1 }))
              .reverse()
              .map(({ receipt, number }) => (
                <li key={receipt.id}>
                  <div className="delivery-head">
                    <strong>Delivery {number}</strong>
                    <span className="muted">
                      {formatDateTime(receipt.receivedAtUtc)} · recorded by {receipt.recordedBy}
                    </span>
                  </div>
                  <ul className="delivery-lines">
                    {receipt.lines.map((l) => (
                      <li key={l.purchaseOrderLineId}>
                        <span>{names.get(l.purchaseOrderLineId) ?? 'Unknown item'}</span>
                        <span className="num">× {l.quantity}</span>
                      </li>
                    ))}
                  </ul>
                </li>
              ))}
          </ol>
        )}
      </div>

      <ConfirmDialog
        open={handoverOpen}
        title="Confirm handover?"
        confirmLabel="Confirm Handover"
        confirmDisabled={handoverNote.length > HANDOVER_NOTE_MAX_LENGTH}
        onConfirm={() => void submitHandover()}
        onCancel={() => setHandoverOpen(false)}
      >
        <p>
          Confirm that all {totals.ordered} items on <strong>{orderNumber(order.id)}</strong> from{' '}
          {order.supplierName} have been handed over.
        </p>
        <div className="field handover-field">
          <label htmlFor="handover-note">Note (optional)</label>
          <textarea
            id="handover-note"
            rows={3}
            value={handoverNote}
            maxLength={HANDOVER_NOTE_MAX_LENGTH}
            placeholder="For example: who received the goods, or where they were delivered"
            onChange={(e) => setHandoverNote(e.target.value)}
          />
        </div>
        <p className="muted">Your name and the time are recorded. A confirmed handover cannot be edited or undone.</p>
      </ConfirmDialog>

      <ConfirmDialog
        open={confirming}
        title="Record this delivery?"
        confirmLabel="Record delivery"
        onConfirm={submit}
        onCancel={() => setConfirming(false)}
      >
        <ul className="delivery-lines confirm-lines">
          {batch.map((e) => (
            <li key={e.line.id}>
              <span>{e.line.productName}</span>
              <span className="num">× {e.quantity}</span>
            </li>
          ))}
        </ul>
        <p className="muted">
          {completes
            ? 'This delivery completes the order.'
            : `${totals.remaining - batchTotal} item${totals.remaining - batchTotal === 1 ? '' : 's'} will still be missing.`}{' '}
          A recorded delivery cannot be edited or deleted.
        </p>
      </ConfirmDialog>
    </section>
  )
}
