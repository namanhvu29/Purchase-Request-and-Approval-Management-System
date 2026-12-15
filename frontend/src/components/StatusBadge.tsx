import { isRequestStatus, STATUS_LABELS, type RequestStatus } from '../api/requests'

interface StatusBadgeProps {
  status: string
  /** Nhãn riêng theo vai trò (ví dụ Requester thấy NeedApproved là "Approved"). */
  labels?: Partial<Record<RequestStatus, string>>
  /** Tô màu như một trạng thái khác, khi vai trò gộp nhiều trạng thái chung một nhãn (ví dụ "Approved"). */
  styleAs?: Partial<Record<RequestStatus, RequestStatus>>
}

/** Nhãn trạng thái có màu; trạng thái lạ (backend thêm sau) vẫn hiển thị tên gốc. */
export function StatusBadge({ status, labels, styleAs }: StatusBadgeProps) {
  const known = isRequestStatus(status)
  const label = known ? (labels?.[status] ?? STATUS_LABELS[status]) : status
  const tone = known ? (styleAs?.[status] ?? status).toLowerCase() : 'unknown'
  return (
    <span className={`status-badge status-${tone}`}>{label}</span>
  )
}
