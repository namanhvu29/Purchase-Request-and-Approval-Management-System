import { listRequests, type RequestStatus, type RequestSummary } from '../../../api/requests'

/** Tải mọi đề xuất (từng trang 100) của một trạng thái; API chưa có danh sách đơn hàng riêng. */
export async function listAllRequests(status: RequestStatus | undefined, signal: AbortSignal): Promise<RequestSummary[]> {
  const items: RequestSummary[] = []
  for (let page = 1; ; page++) {
    const data = await listRequests({ page, pageSize: 100, status }, signal)
    items.push(...data.items)
    if (items.length >= data.totalCount || data.items.length === 0) return items
  }
}
