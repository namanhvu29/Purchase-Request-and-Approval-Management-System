import { useEffect, useMemo, useState, type FormEvent, type ReactNode } from 'react'
import { ApiError } from '../../api/client'
import { createQuotation, listSuppliers, type Supplier } from '../../api/quotations'
import type { RequestDetail } from '../../api/requests'
import { formatMoney } from '../../utils/format'

interface Props {
  request: RequestDetail
  /** Nhà cung cấp đã có báo giá cho đề xuất này (backend chỉ cho mỗi nhà cung cấp một báo giá). */
  quotedSupplierIds: string[]
  onSaved: () => void
  /** Bỏ những gì đang nhập (trang tạo lại form trống). */
  onCancel: () => void
  /** Gọi khi backend báo xung đột (409) để trang tải lại dữ liệu mới nhất. */
  onConflict: () => void
}

type FieldErrors = Partial<Record<'supplier' | 'validUntil' | 'leadTime' | 'shipping' | 'tax', string>>

/** Ngày hôm nay theo giờ máy, dạng yyyy-MM-dd (giá trị nhỏ nhất cho "Valid until"). */
function todayIso(): string {
  const d = new Date()
  const pad = (n: number) => String(n).padStart(2, '0')
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`
}

/** Số không âm hợp lệ, tối đa 2 chữ số thập phân; chuỗi rỗng hoặc sai trả về null. */
function parseMoney(value: string): number | null {
  if (value.trim() === '') return null
  const n = Number(value)
  if (!Number.isFinite(n) || n < 0 || Math.round(n * 100) / 100 !== n) return null
  return n
}

/** Form nhập một báo giá: nhà cung cấp, điều kiện và đơn giá cho từng mặt hàng của đề xuất. */
export function QuotationForm({ request, quotedSupplierIds, onSaved, onCancel, onConflict }: Props) {
  const [suppliers, setSuppliers] = useState<Supplier[] | null>(null)
  const [suppliersError, setSuppliersError] = useState<string | null>(null)
  const [supplierId, setSupplierId] = useState('')
  const [validUntil, setValidUntil] = useState('')
  const [leadTime, setLeadTime] = useState('')
  const [shipping, setShipping] = useState('0')
  const [tax, setTax] = useState('')
  const [prices, setPrices] = useState<Record<string, string>>({})
  const [errors, setErrors] = useState<FieldErrors>({})
  const [priceErrors, setPriceErrors] = useState<Record<string, string>>({})
  const [saving, setSaving] = useState(false)
  const [saveError, setSaveError] = useState<{ message: string; conflict: boolean } | null>(null)

  useEffect(() => {
    const controller = new AbortController()
    // Chỉ lấy nhà cung cấp cùng danh mục với đề xuất (backend cũng từ chối báo giá khác danh mục).
    // Đề xuất cũ chưa có danh mục thì lấy tất cả.
    listSuppliers(request.categoryCode, controller.signal)
      .then(setSuppliers)
      .catch(() => {
        if (!controller.signal.aborted) setSuppliersError('Could not load suppliers.')
      })
    return () => controller.abort()
  }, [request.categoryCode])

  const available = (suppliers ?? []).filter((s) => !quotedSupplierIds.includes(s.id))

  // Xem trước tổng tiền, tính giống backend: thuế làm tròn 2 chữ số.
  const preview = useMemo(() => {
    const subtotal = request.lines.reduce((sum, line) => {
      const price = parseMoney(prices[line.id] ?? '')
      return sum + (price ?? 0) * line.quantity
    }, 0)
    const rate = Number(tax)
    const taxAmount = Number.isFinite(rate) && rate >= 0 ? Math.round(subtotal * rate) / 100 : 0
    const ship = parseMoney(shipping) ?? 0
    return { subtotal, taxAmount, shipping: ship, total: subtotal + taxAmount + ship }
  }, [request.lines, prices, tax, shipping])

  function clearError(field: keyof FieldErrors) {
    setErrors(({ [field]: _, ...rest }) => rest)
  }

  function validate(): boolean {
    const next: FieldErrors = {}
    if (!supplierId) next.supplier = 'Choose a supplier.'
    if (!validUntil) next.validUntil = 'Enter the last day the quotation is valid.'
    else if (validUntil < todayIso()) next.validUntil = 'This date has already passed.'
    const lead = Number(leadTime)
    if (leadTime.trim() === '' || !Number.isInteger(lead) || lead < 0) next.leadTime = 'Enter whole days, 0 or more.'
    if (parseMoney(shipping) === null) next.shipping = 'Enter 0 or more, up to 2 decimals.'
    const rate = Number(tax)
    if (tax.trim() === '' || !Number.isFinite(rate) || rate < 0 || rate > 100) next.tax = 'Enter a rate from 0 to 100.'

    const nextPrices: Record<string, string> = {}
    for (const line of request.lines) {
      const price = parseMoney(prices[line.id] ?? '')
      if (price === null || price <= 0) nextPrices[line.id] = 'Enter a price above 0.'
    }
    setErrors(next)
    setPriceErrors(nextPrices)
    return Object.keys(next).length === 0 && Object.keys(nextPrices).length === 0
  }

  async function submit(e: FormEvent) {
    e.preventDefault()
    if (saving || !validate()) return
    setSaving(true)
    setSaveError(null)
    try {
      await createQuotation(
        request.id,
        {
          supplierId,
          validUntil,
          leadTimeDays: Number(leadTime),
          shippingFee: Number(shipping),
          taxRate: Number(tax),
          lines: request.lines.map((line) => ({ requestLineId: line.id, unitPrice: Number(prices[line.id]) })),
        },
        request.version,
      )
      onSaved()
    } catch (err) {
      const conflict = err instanceof ApiError && err.status === 409
      setSaveError({
        message: conflict
          ? 'The quotation was not saved. The request was changed, it already has 3 quotations, or this supplier already has one. Reload to see the latest quotations.'
          : err instanceof ApiError && err.status === 400
            ? 'The server rejected some values. Check the supplier, the date and the prices.'
            : err instanceof ApiError
              ? err.message
              : 'Could not save the quotation.',
        conflict,
      })
      setSaving(false)
    }
  }

  const field = (
    id: string,
    label: string,
    error: string | undefined,
    input: ReactNode,
  ) => (
    <div className="field">
      <label htmlFor={id}>
        {label} <span className="required">*</span>
      </label>
      {input}
      {error && <span className="error">{error}</span>}
    </div>
  )

  return (
    <form className="panel-card quote-panel" onSubmit={(e) => void submit(e)} noValidate>
      <div className="panel-head">
        <h3>Add Supplier Quotation</h3>
      </div>

      <div className="panel-body">
        {suppliersError && <p className="error">{suppliersError}</p>}
        {request.categoryName && (
          <p className="muted">
            Showing {request.categoryName} suppliers only, the same category as this request.
          </p>
        )}
        {suppliers && available.length === 0 && (
          <p className="muted">
            Every {request.categoryName ? `${request.categoryName} ` : ''}supplier already has a quotation for this
            request.
          </p>
        )}

        <div className="quote-form-row">
          {field(
            'q-supplier',
            'Supplier',
            errors.supplier,
            <select
              id="q-supplier"
              value={supplierId}
              onChange={(e) => {
                setSupplierId(e.target.value)
                clearError('supplier')
              }}
              aria-invalid={errors.supplier ? true : undefined}
              disabled={!suppliers}
            >
              <option value="">{suppliers ? 'Select supplier' : 'Loading…'}</option>
              {available.map((s) => (
                <option key={s.id} value={s.id}>
                  {s.name}
                </option>
              ))}
            </select>,
          )}
          {field(
            'q-valid',
            'Valid until',
            errors.validUntil,
            <input
              id="q-valid"
              type="date"
              min={todayIso()}
              value={validUntil}
              onChange={(e) => {
                setValidUntil(e.target.value)
                clearError('validUntil')
              }}
              aria-invalid={errors.validUntil ? true : undefined}
            />,
          )}
          {field(
            'q-lead',
            'Delivery lead time (days)',
            errors.leadTime,
            <input
              id="q-lead"
              type="number"
              min={0}
              step={1}
              inputMode="numeric"
              value={leadTime}
              onChange={(e) => {
                setLeadTime(e.target.value)
                clearError('leadTime')
              }}
              aria-invalid={errors.leadTime ? true : undefined}
            />,
          )}
        </div>

        <div className="table-wrap">
          <table className="data-table price-table">
            <thead>
              <tr>
                <th scope="col">Item</th>
                <th scope="col" className="num">Quantity</th>
                <th scope="col" className="num">Unit price (VND)</th>
              </tr>
            </thead>
            <tbody>
              {request.lines.map((line) => (
                <tr key={line.id}>
                  <td>{line.productName}</td>
                  <td className="num">{line.quantity}</td>
                  <td className="num">
                    <input
                      type="number"
                      min={0}
                      step="0.01"
                      aria-label={`Unit price for ${line.productName}`}
                      value={prices[line.id] ?? ''}
                      onChange={(e) => {
                        setPrices((p) => ({ ...p, [line.id]: e.target.value }))
                        setPriceErrors(({ [line.id]: _, ...rest }) => rest)
                      }}
                      aria-invalid={priceErrors[line.id] ? true : undefined}
                    />
                    {priceErrors[line.id] && <span className="error">{priceErrors[line.id]}</span>}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        <div className="quote-form-row two">
          {field(
            'q-tax',
            'Tax rate (%)',
            errors.tax,
            <input
              id="q-tax"
              type="number"
              min={0}
              max={100}
              step="0.01"
              placeholder="e.g. 10"
              value={tax}
              onChange={(e) => {
                setTax(e.target.value)
                clearError('tax')
              }}
              aria-invalid={errors.tax ? true : undefined}
            />,
          )}
          {field(
            'q-shipping',
            'Delivery fee (VND)',
            errors.shipping,
            <input
              id="q-shipping"
              type="number"
              min={0}
              step="0.01"
              value={shipping}
              onChange={(e) => {
                setShipping(e.target.value)
                clearError('shipping')
              }}
              aria-invalid={errors.shipping ? true : undefined}
            />,
          )}
        </div>

        <div className="quote-total" aria-live="polite">
          <div className="quote-total-main">
            <span>Total (VND)</span>
            <strong>{preview.subtotal > 0 ? formatMoney(preview.total) : '–'}</strong>
          </div>
          {preview.subtotal > 0 && (
            <p className="muted">
              Items {formatMoney(preview.subtotal)} + tax {formatMoney(preview.taxAmount)} + delivery{' '}
              {formatMoney(preview.shipping)}
            </p>
          )}
        </div>

        {saveError && (
          <div className="notice error" role="alert">
            <span>{saveError.message}</span>
            {saveError.conflict && (
              <button type="button" className="secondary" onClick={onConflict}>
                Reload
              </button>
            )}
          </div>
        )}

        <div className="form-actions">
          <button type="button" className="secondary" onClick={onCancel} disabled={saving}>
            Cancel
          </button>
          <button type="submit" disabled={saving || !suppliers || available.length === 0}>
            {saving ? 'Saving…' : 'Save Quotation'}
          </button>
        </div>
      </div>
    </form>
  )
}
