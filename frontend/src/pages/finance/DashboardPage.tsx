import { BarChart3, PieChart } from 'lucide-react'
import { useSearchParams } from 'react-router-dom'
import { useCategories } from '../../api/catalog'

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

/**
 * Chỉ số hiển thị trên thẻ KPI. Số liệu sẽ lấy từ API tổng hợp của DB-04 (issue #15); đề xuất chưa có báo giá
 * vẫn được đếm nhưng không có giá trị tiền, nên ô tiền hiện "—" chứ không phải 0.
 */
const KPIS = [
  { key: 'requests', label: 'Purchase requests', hint: 'Requests submitted in the period' },
  { key: 'orderedValue', label: 'Ordered value', hint: 'Total of purchase orders created' },
  { key: 'awaiting', label: 'Awaiting delivery', hint: 'Orders with items still missing' },
  { key: 'received', label: 'Fully received', hint: 'Orders received in full or closed' },
] as const

const SUMMARY_COLUMNS = ['Requests', 'Ordered', 'Ordered value', 'Awaiting delivery'] as const

/**
 * Dashboard của Finance Officer: bộ lọc thời gian, thẻ KPI, bảng tổng hợp theo danh mục và chỗ cho hai biểu đồ.
 * Hiện chỉ là bố cục: backend chưa có API tổng hợp (DB-04), nên mọi số liệu hiện "—" và chưa gọi API nào
 * ngoài danh mục sản phẩm (để có tên dòng của bảng).
 */
export function DashboardPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const [categories] = useCategories()

  const range: Range = RANGES.find((r) => r.value === searchParams.get('range'))?.value ?? 'this-month'
  const preset = range === 'custom' ? null : presetDates(range)
  const from = preset?.from ?? searchParams.get('from') ?? presetDates('this-month').from
  const to = preset?.to ?? searchParams.get('to') ?? isoDate(new Date())
  const invalidRange = from > to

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

  return (
    <section>
      <div className="page-header">
        <div>
          <h2>Dashboard</h2>
          <p className="muted">Purchasing and receiving figures for the selected period.</p>
        </div>
      </div>

      <div className="notice warning" role="status">
        <span>
          Dashboard data is not available yet: the summary API has not been built. Figures show “—” until it is
          connected.
        </span>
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

      <div className="kpi-grid">
        {KPIS.map((kpi) => (
          <div key={kpi.key} className="kpi-card">
            <span className="kpi-label">{kpi.label}</span>
            <strong className="kpi-value" aria-label={`${kpi.label}: not available yet`}>
              —
            </strong>
            <span className="muted kpi-hint">{kpi.hint}</span>
          </div>
        ))}
      </div>

      <div className="chart-grid">
        <div className="panel-card">
          <div className="panel-head">
            <h3>Ordered value over time</h3>
          </div>
          <div className="chart-placeholder">
            <BarChart3 size={32} aria-hidden="true" />
            <span>Chart will appear here once the summary API is connected.</span>
          </div>
        </div>
        <div className="panel-card">
          <div className="panel-head">
            <h3>Requests by status</h3>
          </div>
          <div className="chart-placeholder">
            <PieChart size={32} aria-hidden="true" />
            <span>Chart will appear here once the summary API is connected.</span>
          </div>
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
              {categories.kind === 'loading' && (
                <tr>
                  <td colSpan={SUMMARY_COLUMNS.length + 1} className="muted">
                    Loading categories…
                  </td>
                </tr>
              )}
              {categories.kind === 'error' && (
                <tr>
                  <td colSpan={SUMMARY_COLUMNS.length + 1} className="muted">
                    Could not load categories.
                  </td>
                </tr>
              )}
              {categories.kind === 'ready' &&
                categories.categories.map((c) => (
                  <tr key={c.code}>
                    <td>{c.name}</td>
                    {SUMMARY_COLUMNS.map((col) => (
                      <td key={col} className="num muted">
                        —
                      </td>
                    ))}
                  </tr>
                ))}
            </tbody>
            {categories.kind === 'ready' && (
              <tfoot>
                <tr>
                  <th scope="row">Total</th>
                  {SUMMARY_COLUMNS.map((col) => (
                    <td key={col} className="num muted">
                      —
                    </td>
                  ))}
                </tr>
              </tfoot>
            )}
          </table>
        </div>
      </div>
    </section>
  )
}
