import { useEffect, useState } from 'react'
import { apiFetch } from './client'

// Danh mục sản phẩm theo backend/PurchaseRequests.Api/Requests/ProductCatalog.cs.

export interface CatalogItem {
  id: number
  name: string
}

export interface ProductCategory {
  code: string
  name: string
  /** Danh mục Other: không có mặt hàng có sẵn, Requester tự nhập tên hàng. */
  isOther: boolean
  items: CatalogItem[]
}

/** GET /api/catalog/categories — danh mục theo thứ tự hiển thị, Other ở cuối. */
export function listCategories(signal?: AbortSignal): Promise<ProductCategory[]> {
  return apiFetch('/api/catalog/categories', { signal })
}

export type CategoriesState =
  | { kind: 'loading' }
  | { kind: 'error' }
  | { kind: 'ready'; categories: ProductCategory[] }

/** Tải danh mục một lần cho mỗi component; `reload()` thử lại khi lỗi. */
export function useCategories(): [CategoriesState, () => void] {
  const [state, setState] = useState<CategoriesState>({ kind: 'loading' })
  const [reloadKey, setReloadKey] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    setState({ kind: 'loading' })
    listCategories(controller.signal)
      .then((categories) => setState({ kind: 'ready', categories }))
      .catch(() => {
        if (!controller.signal.aborted) setState({ kind: 'error' })
      })
    return () => controller.abort()
  }, [reloadKey])

  return [state, () => setReloadKey((k) => k + 1)]
}
