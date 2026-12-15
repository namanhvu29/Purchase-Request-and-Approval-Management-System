import { RefreshCw } from 'lucide-react'
import { useEffect, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { ApiError } from '../../api/client'
import { listCategories, type ProductCategory } from '../../api/catalog'
import { listSuppliers, type Supplier } from '../../api/quotations'

type LoadState =
  | { kind: 'loading' }
  | { kind: 'error'; message: string }
  | { kind: 'ready'; categories: ProductCategory[]; suppliers: Supplier[] }

const ALL = 'all'

/**
 * Danh sách nhà cung cấp của Procurement Officer, nhóm theo danh mục sản phẩm (mỗi nhà cung cấp thuộc
 * đúng một danh mục). Hiện chỉ để xem; bộ lọc danh mục và ô tìm kiếm lưu trên URL.
 */
export function SuppliersPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const [state, setState] = useState<LoadState>({ kind: 'loading' })
  const [reloadKey, setReloadKey] = useState(0)
  const category = searchParams.get('category') ?? ALL
  const search = searchParams.get('q') ?? ''

  useEffect(() => {
    const controller = new AbortController()
    const { signal } = controller
    setState({ kind: 'loading' })
    Promise.all([listCategories(signal), listSuppliers(null, signal)])
      .then(([categories, suppliers]) => setState({ kind: 'ready', categories, suppliers }))
      .catch((err: unknown) => {
        if (signal.aborted) return
        setState({ kind: 'error', message: err instanceof ApiError ? err.message : 'Could not load suppliers.' })
      })
    return () => controller.abort()
  }, [reloadKey])

  function updateQuery(changes: Record<string, string>) {
    const next = new URLSearchParams(searchParams)
    for (const [key, value] of Object.entries(changes)) {
      if (value && value !== ALL) next.set(key, value)
      else next.delete(key)
    }
    setSearchParams(next, { replace: true })
  }

  const term = search.trim().toLowerCase()
  const groups =
    state.kind === 'ready'
      ? state.categories
          .filter((c) => category === ALL || c.code === category)
          .map((c) => ({
            category: c,
            suppliers: state.suppliers.filter(
              (s) =>
                s.categoryCode === c.code &&
                (!term ||
                  s.name.toLowerCase().includes(term) ||
                  s.code.toLowerCase().includes(term) ||
                  (s.contactEmail ?? '').toLowerCase().includes(term)),
            ),
          }))
          .filter((g) => !term || g.suppliers.length > 0)
      : []
  const shown = groups.reduce((total, g) => total + g.suppliers.length, 0)

  return (
    <section>
      <div className="page-header">
        <div>
          <h2>Suppliers</h2>
          <p className="muted">
            Suppliers grouped by product category. Quotations for a request can only use suppliers from the
            request's category.
          </p>
        </div>
      </div>

      <div className="toolbar">
        <div className="toolbar-filters">
          <label className="inline-field">
            <span>Category</span>
            <select
              value={category}
              onChange={(e) => updateQuery({ category: e.target.value })}
              disabled={state.kind !== 'ready'}
            >
              <option value={ALL}>All categories</option>
              {state.kind === 'ready' &&
                state.categories.map((c) => (
                  <option key={c.code} value={c.code}>
                    {c.name}
                  </option>
                ))}
            </select>
          </label>
          <label className="inline-field">
            <span>Search</span>
            <input
              type="search"
              value={search}
              placeholder="Name, code or email"
              maxLength={100}
              onChange={(e) => updateQuery({ q: e.target.value })}
            />
          </label>
        </div>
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

      {state.kind === 'loading' && <p className="muted">Loading suppliers…</p>}

      {state.kind === 'error' && (
        <div className="notice error" role="alert">
          <span>{state.message}</span>
          <button type="button" className="secondary" onClick={() => setReloadKey((k) => k + 1)}>
            Try again
          </button>
        </div>
      )}

      {state.kind === 'ready' && shown === 0 && (
        <div className="empty-state">
          <p>{term ? 'No suppliers match your search.' : 'No suppliers in this category yet.'}</p>
        </div>
      )}

      {state.kind === 'ready' &&
        shown > 0 &&
        groups.map(({ category: c, suppliers }) => (
          <div key={c.code} className="supplier-group">
            <h3>
              {c.name} <span className="muted">({suppliers.length})</span>
            </h3>
            {suppliers.length === 0 ? (
              <p className="muted">No suppliers in this category yet.</p>
            ) : (
              <div className="table-wrap">
                <table className="data-table">
                  <thead>
                    <tr>
                      <th scope="col">Code</th>
                      <th scope="col">Name</th>
                      <th scope="col">Contact email</th>
                    </tr>
                  </thead>
                  <tbody>
                    {suppliers.map((s) => (
                      <tr key={s.id}>
                        <td className="mono">{s.code}</td>
                        <td>{s.name}</td>
                        <td>
                          {s.contactEmail ? (
                            <a href={`mailto:${s.contactEmail}`}>{s.contactEmail}</a>
                          ) : (
                            <span className="muted">—</span>
                          )}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        ))}
    </section>
  )
}
