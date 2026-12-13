import { useEffect, useState } from 'react'
import { ApiError } from '../../api/client'
import { listQuotations, compareQuotations, type QuotationSummary } from '../../api/quotations'
import { getRequest, getRequestHistory, type HistoryEvent, type RequestDetail } from '../../api/requests'

export type QuotationDataState =
  | { kind: 'loading' }
  | { kind: 'error'; status: number; message: string }
  | { kind: 'ready'; request: RequestDetail; history: HistoryEvent[]; quotations: QuotationSummary[] }

/**
 * Tải đề xuất, lịch sử và báo giá cùng lúc. `order`: "entered" theo thứ tự nhập,
 * "compare" theo tổng tiền tăng dần (rồi thời gian giao). `reload()` tải lại tất cả.
 */
export function useQuotationData(id: string, order: 'entered' | 'compare'): [QuotationDataState, () => void] {
  const [state, setState] = useState<QuotationDataState>({ kind: 'loading' })
  const [reloadKey, setReloadKey] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    setState((s) => (s.kind === 'ready' ? s : { kind: 'loading' }))
    const quotes =
      order === 'compare'
        ? compareQuotations(id, controller.signal).then((c) => c.quotations)
        : listQuotations(id, controller.signal)
    Promise.all([getRequest(id, controller.signal), getRequestHistory(id, controller.signal), quotes])
      .then(([request, history, quotations]) => setState({ kind: 'ready', request, history, quotations }))
      .catch((err: unknown) => {
        if (controller.signal.aborted) return
        if (err instanceof ApiError) setState({ kind: 'error', status: err.status, message: err.message })
        else setState({ kind: 'error', status: 0, message: 'Could not load this request.' })
      })
    return () => controller.abort()
  }, [id, order, reloadKey])

  return [state, () => setReloadKey((k) => k + 1)]
}
