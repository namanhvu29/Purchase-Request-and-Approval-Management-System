import type { RequestStatus } from '../../api/requests'

// Requester chỉ gửi đề xuất về nhu cầu cho Approver; phần báo giá do Procurement Officer gửi.
// Vì vậy bộ lọc chỉ có các trạng thái của bước duyệt nhu cầu.
export const REQUESTER_STATUSES = ['Draft', 'Submitted', 'Returned', 'NeedApproved', 'Rejected'] as const
export type RequesterStatus = (typeof REQUESTER_STATUSES)[number]

export const REQUESTER_LABELS: Partial<Record<RequestStatus, string>> = {
  Draft: 'Draft',
  Submitted: 'Submitted',
  Returned: 'Returned – Need change',
  NeedApproved: 'Approved',
  Rejected: 'Rejected',
}

export function isRequesterStatus(value: string): value is RequesterStatus {
  return (REQUESTER_STATUSES as readonly string[]).includes(value)
}
