import type { RequestStatus } from '../../api/requests'

// Hàng chờ duyệt nhu cầu chỉ có các trạng thái của bước duyệt nhu cầu; báo giá do Finance duyệt.
// Mặc định là Submitted (đang chờ duyệt).
export const APPROVER_STATUSES = ['Submitted', 'NeedApproved', 'Returned', 'Rejected'] as const
export type ApproverStatus = (typeof APPROVER_STATUSES)[number]

// Đề xuất đang ở bước báo giá hoặc đã duyệt báo giá cũng là đã được duyệt nhu cầu, nên hiển thị "Approved".
export const APPROVER_LABELS: Partial<Record<RequestStatus, string>> = {
  Submitted: 'Waiting for approval',
  NeedApproved: 'Approved',
  QuotationSubmitted: 'Approved',
  QuotationReturned: 'Approved',
  Returned: 'Returned',
  Rejected: 'Rejected',
  QuoteApproved: 'Approved',
  Ordered: 'Approved',
  PartiallyReceived: 'Approved',
  Received: 'Approved',
  Closed: 'Approved',
}

// Mọi trạng thái hiện "Approved" dùng chung màu xanh của NeedApproved.
export const APPROVER_STYLE_AS: Partial<Record<RequestStatus, RequestStatus>> = Object.fromEntries(
  Object.entries(APPROVER_LABELS)
    .filter(([, label]) => label === 'Approved')
    .map(([status]) => [status, 'NeedApproved']),
)

export function isApproverStatus(value: string): value is ApproverStatus {
  return (APPROVER_STATUSES as readonly string[]).includes(value)
}
