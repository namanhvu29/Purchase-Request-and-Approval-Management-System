import { BarChart3, Download, PieChart, RefreshCw } from 'lucide-react'
import { useEffect, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { ApiError } from '../../api/client'
import { exportDashboardCsv, getDashboardSummary, type DashboardSummary, type OrderAmountByDate } from '../../api/dashboard'
import { downloadBlob } from '../../utils/download'
import { formatMoney } from '../../utils/format'

/**
 * Khoảng thời gian nhanh; Custom cho chọn ngày. Giá trị lưu trên URL (`?range=`, `?from=`, `?to=`)
 * để tải lại trang hoặc gửi đường dẫn vẫn giữ bộ lọc.
 */
const RANGES = [
  { value: 'this-month', label: 'This month' },
  { value: 'last-30-days', label: 'Last 30 days' },
  { value: 'this-quarter', label: 'This quarter' },
  { value: 'this-year', label: 'This year' },
  { value: 'custom', label: 'Custom range' },
] as const
type Range = (typeof RANGES)[number]['value']

/** yyyy-MM-dd theo giờ máy. */
function isoDate(date: Date): string {
  const pad = (n: number) => String(n).padStart(2, '0')
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`
}

/** Ngày bắt đầu và kết thúc (gồm cả hai ngày) của một khoảng nhanh, tính đến hôm nay. */
function presetDates(range: Exclude<Range, 'custom'>, today = new Date()): { from: string; to: string } {
  const y = today.getFullYear()
  const m = today.getMonth()
  const start = {
    'this-month': new Date(y, m, 1),
    'last-30-days': new Date(y, m, today.getDate() - 29),
    'this-quarter': new Date(y, m - (m % 3), 1),
    'this-year': new Date(y, 0, 1),
  }[range]
  return { from: isoDate(start), to: isoDate(today) }
}

const SUMMARY_COLUMNS = ['Requests', 'Orders', 'Ordered value', 'Awaiting delivery'] as const

const countFormat = new Intl.NumberFormat('en-GB')
const shortDay = new Intl.DateTimeFormat('en-GB', { day: 'numeric', month: 'short' })
const monthName = new Intl.DateTimeFormat('en-GB', { month: 'short', year: 'numeric' })
const compactMoney = new Intl.NumberFormat('en-GB', { notation: 'compact', maximumFractionDigits: 1 })

/** Nhãn trạng thái đề xuất; trạng thái lạ thì tách chữ hoa, ví dụ "QuoteApproved" → "Quote approved". */
const STATUS_LABELS: Record<string, string> = {
  Draft: 'Draft',
  Submitted: 'Waiting for approval',
  NeedApproved: 'Need approved',
  Returned: 'Returned',
  Rejected: 'Rejected',
  QuotationSubmitted: 'Quotation submitted',
  QuotationReturned: 'Quotation returned',
  QuoteApproved: 'Quote approved',
  Ordered: 'Ordered',
  PartiallyReceived: 'Partially received',
  Received: 'Received',
  Closed: 'Closed',
}

function statusLabel(status: string): string {
  if (STATUS_LABELS[status]) return STATUS_LABELS[status]
  const words = status.replace(/([a-z])([A-Z])/g, '$1 $2').toLowerCase()
  return words.charAt(0).toUpperCase() + words.slice(1)
}

function parseDay(value: string): Date {
  const [y, m, d] = value.split('-').map(Number)
  return new Date(y, m - 1, d)
}

interface Bar {
  key: string
  label: string
  amount: number
  orders: number
}

/**
 * Cột của biểu đồ giá trị đặt hàng: API chỉ trả những ngày có đơn, nên điền 0 cho ngày trống để trục thời gian liền mạch.
 * Khoảng dài hơn 62 ngày thì gộp theo tháng cho dễ đọc.
 */
function buildBars(rows: OrderAmountByDate[], from: string, to: string): Bar[] {
  const start = parseDay(from)
  const end = parseDay(to)
  const byMonth = (end.getTime() - start.getTime()) / 86_400_000 > 62
  const keyOf = (d: Date) =>
    byMonth ? `${d.getFullYear()}-${d.getMonth()}` : `${d.getFullYear()}-${d.getMonth()}-${d.getDate()}`
  const bars = new Map<string, Bar>()
  for (let d = new Date(start); d <= end; d.setDate(d.getDate() + 1)) {
    const key = keyOf(d)
    if (!bars.has(key)) {
      bars.set(key, { key, label: byMonth ? monthName.format(d) : shortDay.format(d), amount: 0, orders: 0 })
    }
  }
  for (const row of rows) {
    const bar = bars.get(keyOf(parseDay(row.date)))
    if (!bar) continue
    bar.amount += row.amount ?? 0
    bar.orders += row.orderCount
  }
  return [...bars.values()]
}

type LoadState =
  | { kind: 'idle' }
  | { kind: 'loading'; previous: DashboardSummary | null }
  | { kind: 'ready'; data: DashboardSummary }
  | { kind: 'error'; message: string }

/**
 * Dashboard của Finance Officer: bộ lọc thời gian, 4 thẻ KPI, 2 biểu đồ và bảng tổng hợp theo danh mục,
 * lấy từ GET /api/dashboard/fo/summary. Đổi khoảng thời gian thì tải lại; phản hồi cũ bị hủy để không ghi đè số mới.
 */
export function DashboardPage() {
  const [searchParams, setSearchParams] = useSearchParams()

  const range: Range = RANGES.find((r) => r.value === searchParams.get('range'))?.value ?? 'this-month'
  const preset = range === 'custom' ? null : presetDates(range)
  const from = preset?.from ?? searchParams.get('from') ?? presetDates('this-month').from
  const to = preset?.to ?? searchParams.get('to') ?? isoDate(new Date())
  const invalidRange = from > to

  const [state, setState] = useState<LoadState>({ kind: 'idle' })
  const [reloadKey, setReloadKey] = useState(0)
  const [exporting, setExporting] = useState(false)
  const [exportError, setExportError] = useState<string | null>(null)

  async function handleExport() {
    if (invalidRange || exporting) return
    setExporting(true)
    setExportError(null)
    try {
      const file = await exportDashboardCsv(from, to)
      downloadBlob(file, `fo-dashboard-${from.replaceAll('-', '')}-${to.replaceAll('-', '')}.csv`)
    } catch (err) {
      setExportError(err instanceof ApiError ? err.message : 'Could not download the CSV report.')
    } finally {
      setExporting(false)
    }
  }

  useEffect(() => {
    if (invalidRange) return
    const controller = new AbortController()
    setState((s) => ({ kind: 'loading', previous: s.kind === 'ready' ? s.data : s.kind === 'loading' ? s.previous : null }))
    getDashboardSummary(from, to, controller.signal)
      .then((data) => setState({ kind: 'ready', data }))
      .catch((err: unknown) => {
        if (controller.signal.aborted) return
        setState({
          kind: 'error',
          message:
            err instanceof ApiError && err.status === 400
              ? 'The server rejected this period. Check the start and end dates.'
              : err instanceof ApiError
                ? err.message
                : 'Could not load dashboard figures.',
        })
      })
    return () => controller.abort()
  }, [from, to, invalidRange, reloadKey])

  function update(changes: Record<string, string | null>) {
    const next = new URLSearchParams(searchParams)
    for (const [key, value] of Object.entries(changes)) {
      if (value) next.set(key, value)
      else next.delete(key)
    }
    setSearchParams(next, { replace: true })
  }

  function changeRange(value: Range) {
    if (value === 'custom') update({ range: 'custom', from, to })
    else update({ range: value === 'this-month' ? null : value, from: null, to: null })
  }

  // Trong lúc tải khoảng mới vẫn hiện số cũ (làm mờ) để bố cục không nhảy.
  const data = state.kind === 'ready' ? state.data : state.kind === 'loading' ? state.previous : null
  const loading = state.kind === 'loading'
  const kpis = data?.kpis
  const totalOrders = data ? data.charts.orderAmountByDate.reduce((sum, d) => sum + d.orderCount, 0) : 0

  const kpiCards = [
    {
      key: 'requests',
      label: 'Purchase requests',
      value: kpis ? countFormat.format(kpis.requestCount) : '—',
      hint: kpis
        ? `${countFormat.format(kpis.unquotedRequestCount)} without a quotation · ${countFormat.format(kpis.rejectedOrReturnedCount)} rejected or returned`
        : 'Requests submitted in the period',
    },
    {
      key: 'orderedValue',
      label: 'Ordered value',
      value: kpis ? formatMoney(kpis.totalOrderAmount) : '—',
      hint: 'Purchase orders in the period, including tax and shipping',
    },
    {
      key: 'awaiting',
      label: 'Awaiting delivery',
      value: kpis ? countFormat.format(kpis.awaitingDeliveryCount) : '—',
      hint: kpis
        ? `Orders with items still missing (${countFormat.format(kpis.missingQuantity)} items)`
        : 'Orders with items still missing',
    },
    {
      key: 'received',
      label: 'Fully received',
      value: kpis ? countFormat.format(kpis.fullyReceivedCount) : '—',
      hint: 'Orders received in full',
    },
  ]

  const bars = data ? buildBars(data.charts.orderAmountByDate, data.filter.fromDate, data.filter.toDate) : []
  const maxBar = Math.max(0, ...bars.map((b) => b.amount))
  const statuses = data ? [...data.charts.requestsByStatus].sort((a, b) => b.count - a.count) : []
  const maxStatus = Math.max(0, ...statuses.map((s) => s.count))

  return (
    <section>
      <div className="page-header">
        <div>
          <h2>Dashboard</h2>
          <p className="muted">Purchasing and receiving figures for the selected period.</p>
        </div>
        <div className="dashboard-actions">
          <button
            type="button"
            className="secondary icon-text"
            onClick={() => setReloadKey((k) => k + 1)}
            disabled={loading || invalidRange}
          >
            <RefreshCw size={16} aria-hidden="true" />
            Refresh
          </button>
          <button type="button" className="icon-text" disabled={invalidRange || exporting} onClick={() => void handleExport()}>
            <Download size={16} aria-hidden="true" />
            {exporting ? 'Exporting…' : 'Export PO details CSV'}
          </button>
        </div>
      </div>

      <div className="toolbar dashboard-filters">
        <div className="toolbar-filters">
          <label className="inline-field">
            <span>Period</span>
            <select value={range} onChange={(e) => changeRange(e.target.value as Range)}>
              {RANGES.map((r) => (
                <option key={r.value} value={r.value}>
                  {r.label}
                </option>
              ))}
            </select>
          </label>
          <label className="inline-field">
            <span>From</span>
            <input
              type="date"
              value={from}
              max={to}
              disabled={range !== 'custom'}
              aria-invalid={invalidRange ? 'true' : undefined}
              onChange={(e) => update({ from: e.target.value || null })}
            />
          </label>
          <label className="inline-field">
            <span>To</span>
            <input
              type="date"
              value={to}
              min={from}
              disabled={range !== 'custom'}
              aria-invalid={invalidRange ? 'true' : undefined}
              onChange={(e) => update({ to: e.target.value || null })}
            />
          </label>
        </div>
        {invalidRange && <span className="error">The start date must be on or before the end date.</span>}
      </div>

      {exportError && <div className="notice error dashboard-notice" role="alert">{exportError}</div>}

      {state.kind === 'error' && !invalidRange && (
        <div className="notice error dashboard-notice" role="alert">
          <span>{state.message}</span>
          <button type="button" className="secondary" onClick={() => setReloadKey((k) => k + 1)}>
            Try again
          </button>
        </div>
      )}

      <div className={loading ? 'dashboard-body is-loading' : 'dashboard-body'} aria-busy={loading}>
        <div className="kpi-grid">
          {kpiCards.map((kpi) => (
            <div key={kpi.key} className="kpi-card">
              <span className="kpi-label">{kpi.label}</span>
              <strong className="kpi-value">{kpi.value}</strong>
              <span className="muted kpi-hint">{kpi.hint}</span>
            </div>
          ))}
        </div>

        <div className="chart-grid">
          <div className="panel-card">
            <div className="panel-head">
              <h3>Ordered value over time</h3>
            </div>
            {!data || maxBar === 0 ? (
              <div className="chart-placeholder">
                <BarChart3 size={32} aria-hidden="true" />
                <span>{data ? 'No purchase orders in this period.' : loading ? 'Loading…' : 'No data.'}</span>
              </div>
            ) : (
              <div className="bar-chart" role="img" aria-label="Ordered value per period">
                <div className="bar-chart-scale muted">
                  <span>₫{compactMoney.format(maxBar)}</span>
                  <span>₫0</span>
                </div>
                <div className="bar-chart-bars" style={{ gridTemplateColumns: `repeat(${bars.length}, minmax(0, 1fr))` }}>
                  {bars.map((b) => (
                    <div
                      key={b.key}
                      className="bar"
                      title={`${b.label}: ${formatMoney(b.amount)} · ${b.orders} order${b.orders === 1 ? '' : 's'}`}
                    >
                      <span className="bar-fill" style={{ height: `${(b.amount / maxBar) * 100}%` }} />
                    </div>
                  ))}
                </div>
                <div className="bar-chart-axis muted">
                  <span>{bars[0]?.label}</span>
                  <span>{bars[bars.length - 1]?.label}</span>
                </div>
              </div>
            )}
          </div>

          <div className="panel-card">
            <div className="panel-head">
              <h3>Requests by status</h3>
            </div>
            {!data || statuses.length === 0 ? (
              <div className="chart-placeholder">
                <PieChart size={32} aria-hidden="true" />
                <span>{data ? 'No requests in this period.' : loading ? 'Loading…' : 'No data.'}</span>
              </div>
            ) : (
              <ul className="status-bars">
                {statuses.map((s) => (
                  <li key={s.status}>
                    <span className="status-bar-label">{statusLabel(s.status)}</span>
                    <span className="status-bar-track" aria-hidden="true">
                      <span className="status-bar-fill" style={{ width: `${(s.count / maxStatus) * 100}%` }} />
                    </span>
                    <span className="status-bar-count">{countFormat.format(s.count)}</span>
                  </li>
                ))}
              </ul>
            )}
          </div>
        </div>

        <div className="panel-card">
          <div className="panel-head">
            <h3>Summary by category</h3>
          </div>
          <div className="table-wrap flush-table">
            <table className="data-table">
              <thead>
                <tr>
                  <th scope="col">Category</th>
                  {SUMMARY_COLUMNS.map((c) => (
                    <th key={c} scope="col" className="num">
                      {c}
                    </th>
                  ))}
                </tr>
              </thead>
              <tbody>
                {!data && (
                  <tr>
                    <td colSpan={SUMMARY_COLUMNS.length + 1} className="muted">
                      {loading ? 'Loading…' : 'No data.'}
                    </td>
                  </tr>
                )}
                {data?.categorySummary.map((c) => (
                  <tr key={c.categoryId}>
                    <td>{c.categoryName}</td>
                    <td className="num">{countFormat.format(c.requestCount)}</td>
                    <td className="num">{countFormat.format(c.orderCount)}</td>
                    <td className="num">{formatMoney(c.amount)}</td>
                    <td className="num">{countFormat.format(c.awaitingDeliveryOrderCount)}</td>
                  </tr>
                ))}
              </tbody>
              {kpis && (
                <tfoot>
                  <tr>
                    <th scope="row">Total</th>
                    <td className="num">{countFormat.format(kpis.requestCount)}</td>
                    <td className="num">{countFormat.format(totalOrders)}</td>
                    <td className="num">{formatMoney(kpis.totalOrderAmount)}</td>
                    <td className="num">{countFormat.format(kpis.awaitingDeliveryCount)}</td>
                  </tr>
                </tfoot>
              )}
            </table>
          </div>
        </div>
      </div>
    </section>
  )
}
