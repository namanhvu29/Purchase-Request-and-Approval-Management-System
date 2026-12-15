import { RefreshCw } from 'lucide-react'
import { useEffect, useState } from 'react'
import { ApiError } from '../../api/client'
import {
  currentUtcMonth,
  getCurrentBudget,
  MAX_BUDGET_YEAR,
  MIN_BUDGET_YEAR,
  setMonthlyBudget,
  toMonthKey,
  type MonthlyBudget,
} from '../../api/budgets'
import { ConfirmDialog } from '../../components/ConfirmDialog'
import { formatMoney } from '../../utils/format'

const MONTHS = [
  'January', 'February', 'March', 'April', 'May', 'June',
  'July', 'August', 'September', 'October', 'November', 'December',
]

/** Giới hạn cột decimal(18,2) của backend; VND không có phần lẻ. */
const MAX_AMOUNT_DIGITS = 15
const amountFormat = new Intl.NumberFormat('en-US')

function monthLabel(year: number, month: number): string {
  return `${MONTHS[month - 1]} ${year}`
}

/** Chỉ giữ chữ số rồi thêm dấu phẩy ngăn cách hàng nghìn, ví dụ "12500000" → "12,500,000". */
function formatAmountInput(raw: string): string {
  const digits = raw.replace(/\D/g, '').replace(/^0+(?=\d)/, '').slice(0, MAX_AMOUNT_DIGITS)
  return digits === '' ? '' : amountFormat.format(Number(digits))
}

function parseAmount(text: string): number | null {
  const digits = text.replace(/,/g, '')
  return /^\d+$/.test(digits) ? Number(digits) : null
}

type CurrentState =
  | { kind: 'loading' }
  | { kind: 'ready'; budget: MonthlyBudget }
  | { kind: 'missing' }
  | { kind: 'error'; message: string }

/**
 * Màn Monthly Budget của Administrator: đặt ngân sách (VND) cho một tháng qua API, xem ngân sách còn lại
 * của tháng hiện tại. Backend chưa có API đọc ngân sách của tháng khác nên form báo rõ khi chọn tháng khác.
 */
export function MonthlyBudgetPage() {
  const now = currentUtcMonth()
  const currentKey = toMonthKey(now.year, now.month)

  const [current, setCurrent] = useState<CurrentState>({ kind: 'loading' })
  const [reloadKey, setReloadKey] = useState(0)

  const [month, setMonth] = useState(now.month)
  const [yearText, setYearText] = useState(String(now.year))
  const [amountText, setAmountText] = useState('')
  const [showErrors, setShowErrors] = useState(false)
  const [confirming, setConfirming] = useState(false)
  const [saving, setSaving] = useState(false)
  const [saveError, setSaveError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)

  useEffect(() => {
    const controller = new AbortController()
    setCurrent({ kind: 'loading' })
    getCurrentBudget(controller.signal)
      .then((budget) => setCurrent({ kind: 'ready', budget }))
      .catch((err: unknown) => {
        if (controller.signal.aborted) return
        if (err instanceof ApiError && err.status === 404) setCurrent({ kind: 'missing' })
        else setCurrent({ kind: 'error', message: err instanceof ApiError ? err.message : 'Could not load the budget.' })
      })
    return () => controller.abort()
  }, [reloadKey])

  const year = /^\d{4}$/.test(yearText) ? Number(yearText) : null
  const yearError =
    year === null || year < MIN_BUDGET_YEAR || year > MAX_BUDGET_YEAR
      ? `Enter a year from ${MIN_BUDGET_YEAR} to ${MAX_BUDGET_YEAR}.`
      : null
  const amount = parseAmount(amountText)
  const amountError = amount === null ? 'Enter the budget in VND, as a whole number.' : null
  const selectedKey = year !== null && !yearError ? toMonthKey(year, month) : null
  const isCurrentMonth = selectedKey === currentKey
  const selectedLabel = year !== null && !yearError ? monthLabel(year, month) : null

  function review() {
    setShowErrors(true)
    setNotice(null)
    if (yearError || amountError) return
    setSaveError(null)
    setConfirming(true)
  }

  async function save() {
    if (selectedKey === null || amount === null) return
    setSaving(true)
    setSaveError(null)
    try {
      const saved = await setMonthlyBudget(selectedKey, amount)
      const savedLabel = monthLabel(Math.floor(saved.monthKey / 100), saved.monthKey % 100)
      setNotice(`Budget for ${savedLabel} saved: ${formatMoney(saved.availableAmount)} available.`)
      setConfirming(false)
      setShowErrors(false)
      setAmountText('')
      if (saved.monthKey === currentKey) setCurrent({ kind: 'ready', budget: saved })
    } catch (err) {
      setSaveError(
        err instanceof ApiError && err.status === 400
          ? 'The server rejected this month or amount. Check them and try again.'
          : err instanceof ApiError
            ? err.message
            : 'Could not save the budget. Please try again.',
      )
    } finally {
      setSaving(false)
    }
  }

  return (
    <section className="form-page">
      <div className="page-header">
        <div>
          <h2>Monthly Budget</h2>
          <p className="muted">Set the purchasing budget available for a month. Finance approvals are deducted from it.</p>
        </div>
      </div>

      {notice && (
        <div className="notice success" role="status">
          <span>{notice}</span>
          <button type="button" className="secondary" onClick={() => setNotice(null)}>
            Dismiss
          </button>
        </div>
      )}

      <div className="panel-card budget-current">
        <div className="panel-head">
          <h3>Current month · {monthLabel(now.year, now.month)}</h3>
          <button
            type="button"
            className="secondary icon-text"
            onClick={() => setReloadKey((k) => k + 1)}
            disabled={current.kind === 'loading'}
          >
            <RefreshCw size={16} aria-hidden="true" />
            Refresh
          </button>
        </div>
        <div className="panel-body">
          {current.kind === 'loading' && <p className="muted">Loading the budget…</p>}
          {current.kind === 'ready' && (
            <dl className="budget-figures">
              <div>
                <dt>Available budget</dt>
                <dd className="budget-amount">{formatMoney(current.budget.availableAmount)}</dd>
              </div>
            </dl>
          )}
          {current.kind === 'missing' && (
            <p className="muted">
              No budget has been set for {monthLabel(now.year, now.month)} yet. Finance cannot approve quotations until
              one is set.
            </p>
          )}
          {current.kind === 'error' && (
            <div className="notice error" role="alert">
              <span>{current.message}</span>
              <button type="button" className="secondary" onClick={() => setReloadKey((k) => k + 1)}>
                Try again
              </button>
            </div>
          )}
          <p className="field-hint muted">
            The figure is what is left after approved quotations. Months follow UTC, so until 07:00 on the 1st (Vietnam
            time) the server still uses the previous month.
          </p>
        </div>
      </div>

      <form
        className="card budget-form"
        noValidate
        onSubmit={(e) => {
          e.preventDefault()
          review()
        }}
      >
        <h3>Set a budget</h3>

        <div className="budget-period">
          <div className="field">
            <label htmlFor="budget-month">Month</label>
            <select id="budget-month" value={month} onChange={(e) => setMonth(Number(e.target.value))}>
              {MONTHS.map((name, i) => (
                <option key={name} value={i + 1}>
                  {name}
                </option>
              ))}
            </select>
          </div>
          <div className="field">
            <label htmlFor="budget-year">Year</label>
            <input
              id="budget-year"
              inputMode="numeric"
              maxLength={4}
              value={yearText}
              onChange={(e) => setYearText(e.target.value.replace(/\D/g, ''))}
              aria-invalid={showErrors && yearError ? true : undefined}
            />
          </div>
        </div>
        {showErrors && yearError && <span className="field-hint text-danger">{yearError}</span>}

        {selectedLabel &&
          (isCurrentMonth ? (
            <div className="notice info budget-month-note">
              <span>
                {current.kind === 'ready'
                  ? `${selectedLabel} is the current month: ${formatMoney(current.budget.availableAmount)} is available now. Saving replaces it.`
                  : current.kind === 'missing'
                    ? `${selectedLabel} is the current month and has no budget yet.`
                    : `${selectedLabel} is the current month.`}
              </span>
            </div>
          ) : (
            <div className="notice warning budget-month-note" role="note">
              <span>
                The server cannot show budgets for months other than the current one yet, so the amount already
                saved for {selectedLabel} (if any) is unknown here. Saving replaces it.
              </span>
            </div>
          ))}

        <div className="field">
          <label htmlFor="budget-amount">
            Available budget (VND) <span className="required">*</span>
          </label>
          <div className="amount-input">
            <input
              id="budget-amount"
              inputMode="numeric"
              autoComplete="off"
              placeholder="e.g. 50,000,000"
              value={amountText}
              onChange={(e) => setAmountText(formatAmountInput(e.target.value))}
              aria-invalid={showErrors && amountError ? true : undefined}
              aria-describedby="budget-amount-hint"
            />
            <span className="amount-unit" aria-hidden="true">
              ₫
            </span>
          </div>
          <span
            id="budget-amount-hint"
            className={showErrors && amountError ? 'field-hint text-danger' : 'field-hint muted'}
          >
            {showErrors && amountError
              ? amountError
              : 'The amount still available to spend this month. It replaces the saved figure; it is not added to it.'}
          </span>
        </div>

        <div className="form-actions">
          <button type="submit">Save budget</button>
        </div>
      </form>

      <ConfirmDialog
        open={confirming}
        title="Save monthly budget?"
        confirmLabel={saving ? 'Saving…' : 'Save budget'}
        confirmDisabled={saving}
        onConfirm={save}
        onCancel={() => {
          if (!saving) setConfirming(false)
        }}
      >
        {selectedLabel && amount !== null && (
          <>
            <p>
              Set the available budget for <strong>{selectedLabel}</strong> to <strong>{formatMoney(amount)}</strong>.
            </p>
            <p className="muted">
              {isCurrentMonth && current.kind === 'ready'
                ? `This replaces the ${formatMoney(current.budget.availableAmount)} available now.`
                : isCurrentMonth
                  ? 'No budget is set for this month yet.'
                  : 'Any amount already saved for this month is replaced.'}
            </p>
            {saveError && (
              <div className="notice error" role="alert">
                <span>{saveError}</span>
              </div>
            )}
          </>
        )}
      </ConfirmDialog>
    </section>
  )
}
