import { isRequestStatus, STATUS_LABELS, type RequestStatus } from '../api/requests'

interface StatusBadgeProps {
  status: string
  /** Nhãn riêng theo vai trò (ví dụ Requester thấy NeedApproved là "Approved"). */
  labels?: Partial<Record<RequestStatus, string>>
}

/** Nhãn trạng thái có màu; trạng thái lạ (backend thêm sau) vẫn hiển thị tên gốc. */
export function StatusBadge({ status, labels }: StatusBadgeProps) {
  const known = isRequestStatus(status)
  const label = known ? (labels?.[status] ?? STATUS_LABELS[status]) : status
  return (
    <span className={`status-badge status-${known ? status.toLowerCase() : 'unknown'}`}>{label}</span>
  )
}
